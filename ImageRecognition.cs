using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;

namespace WinEvents
{
    public class ImageRecognition
    {
        public ImageRecognition()
        {

        }


        /// <summary>
        /// 图像法判断当前点击位置元素是否属于list/table
        /// </summary>
        /// <param name="image_path">截图路径</param>
        /// <param name="mouse_x">鼠标坐标</param>
        /// <param name="mouse_y">鼠标坐标</param>
        /// <returns>0-none 1-横向list 2-纵向list 3-table</returns>
        public static int check_list(string image_path, int mouse_x, int mouse_y)
        {
            Point mouse_point = new Point(mouse_x, mouse_y);
            //1.Bouding Rectangle
            Mat image1 = CvInvoke.Imread(image_path);
            Mat dst = image1.Clone();
            Mat image0 = image1.Clone();
            // 转为灰度
            Mat image2 = new Mat();
            CvInvoke.CvtColor(image0.Clone(), image2, ColorConversion.Bgr2Gray);
            //图片降噪
            /*Mat image3 = new Mat();
            CvInvoke.GaussianBlur(image0.Clone(), image3, new Size(3, 3), 4);
            CvInvoke.Blur(image3, image3, new Size(3, 3), new Point(-1, -1));*/
            //Canny
            Mat image4 = new Mat();
            CvInvoke.Canny(image0.Clone(), image4, 50, 150);
            //CvInvoke.Imshow("Canny 50,150", image4);
            image4.Save(Global.log_dir + "canny" + ".jpg");
            //dilate
            Mat kernel = CvInvoke.GetStructuringElement(ElementShape.Rectangle, new Size(5, 5), new Point(-1, -1));
            CvInvoke.Dilate(image4, image4, kernel, new Point(-1, -1), 1, BorderType.Default, new MCvScalar());  //膨胀连通区域
                                                                                                                 //CvInvoke.Imshow("dilate", image4);
            image4.Save(Global.log_dir + "dilate" + ".jpg");
            //contour
            VectorOfVectorOfPoint contours = new VectorOfVectorOfPoint();
            VectorOfRect hierarchy = new VectorOfRect();
            CvInvoke.FindContours(image4, contours, hierarchy, RetrType.External, ChainApproxMethod.ChainApproxNone);

            Queue<Rectangle> rect_queue = new Queue<Rectangle>(); //待合并的长方形队列
            for (int i = 0; i < contours.Size; i++)
            {
                Rectangle rect = CvInvoke.BoundingRectangle(contours[i]);   //外接矩形
                rect_queue.Enqueue(rect);
                int width = rect.Width;
                int height = rect.Height;
                CvInvoke.Rectangle(dst, rect, new MCvScalar(0, 0, 255), 2);

                //3.尝试使用Tesseract OCR
                /*//创建作图区域
                Bitmap ori_img = new Bitmap(this_frame);
                Bitmap rect_img = new Bitmap(width, height);    //截取的图片   
                Graphics g = Graphics.FromImage(rect_img);
                g.DrawImage(ori_img, 0, 0, rect, GraphicsUnit.Pixel);
                //ocr识别
                var ocr = new TesseractEngine(Application.StartupPath, "chi_sim", EngineMode.Default);
                BitmapToPixConverter b2p = new BitmapToPixConverter();
                Pix rect_pix = b2p.Convert(rect_img);
                var res_page = ocr.Process(rect_pix);
                Debug.WriteLine("OCR:"+i.ToString());
                Debug.WriteLine(res_page.GetText().Trim());
                rect_pix.Dispose();
                res_page.Dispose();*/

            }
            CvInvoke.Circle(dst, mouse_point, 8, new MCvScalar(0, 0, 255), 8);
            CvInvoke.Imshow("bounding rectangle", dst);
            dst.Save(Global.log_dir + "BoundingRectangle" + ".jpg"); //保存在log里

            //2.尝试合并Bouding Rectangle
            List<Rectangle> merged_list = new List<Rectangle>();
            while (rect_queue.Count > 0)
            {    //队不为空时
                 //能合并，删除两个元素，新元素入队
                Rectangle cur_rect = rect_queue.Dequeue();
                bool if_merge = false;
                for (int i = 0; i < merged_list.Count; i++)
                {
                    if (check_merge_rect(cur_rect, merged_list[i]))
                    {
                        Rectangle new_rect = merge_rect(cur_rect, merged_list[i]);
                        rect_queue.Enqueue(new_rect);
                        merged_list.RemoveAt(i);
                        if_merge = true;
                        break;
                    }
                }
                //不能和现有元素合并，就插入merged_list
                if (!if_merge)
                {
                    merged_list.Add(cur_rect);
                }
            }
            //画图
            Mat merged_dst = image1.Clone();
            foreach (Rectangle rect in merged_list)
            {
                if (rect.Width > 20 && rect.Height > 10)
                {
                    CvInvoke.Rectangle(merged_dst, rect, new MCvScalar(0, 0, 255), 2);
                }
            }
            CvInvoke.Circle(merged_dst, mouse_point, 8, new MCvScalar(0, 0, 255), 8);
            CvInvoke.Imshow("merged bounding rectangle", merged_dst);
            merged_dst.Save(Global.log_dir + "MergedBoundingRectangle" + ".jpg"); //保存在log里

            //3.尝试使用百度OCR
            /*var API_KEY = "bLPa9uaZsBjZ2V75WMHkaf5w";
            var SECRET_KEY = "1sx4baO3ZjBzb8MVYSyUMOdiBv35SDXG";
            var client = new Ocr(API_KEY, SECRET_KEY);
            var baidu_image = File.ReadAllBytes(this_frame);
            var result = client.GeneralBasic(baidu_image);  
            Debug.WriteLine(result);*/

            //4. 尝试判断list/table
            //找到鼠标所在的最小矩形
            Rectangle mouse_rect = new Rectangle(0, 0, 0, 0);
            bool found = false;
            foreach (Rectangle rect in merged_list)
            {
                if (rect.Contains(mouse_point) && (mouse_rect.Width > rect.Width || mouse_rect.Width == 0))
                {
                    mouse_rect = rect;
                    found = true;
                }
            }
            if (found)
            {
                //找所有x/y方向sibling
                List<Rectangle> x_sibling_list = new List<Rectangle>();
                List<Rectangle> y_sibling_list = new List<Rectangle>();
                foreach (Rectangle rect in merged_list)
                {
                    //垂直方向（x方向重叠）的sibling
                    if (check_overlap_x(rect, mouse_rect, 0.8) && rect.Width > 20 && rect.Height > 10
                        && (check_line_align(rect.Left, mouse_rect.Left) || check_line_align(rect.Right, mouse_rect.Right) || check_line_align((rect.Left + rect.Right) / 2, (mouse_rect.Left + mouse_rect.Right) / 2))
                        && 0.6 * ((double)mouse_rect.Height) < (double)rect.Height && (double)rect.Height < 1.4 * ((double)mouse_rect.Height))
                        x_sibling_list.Add(rect);
                    //水平方向（y方向重叠）的sibling
                    if (check_overlap_y(rect, mouse_rect, 0.8) && rect.Width > 20 && rect.Height > 10
                        && (check_line_align(rect.Top, mouse_rect.Top) || check_line_align(rect.Bottom, mouse_rect.Bottom) || check_line_align((rect.Top + rect.Bottom) / 2, (mouse_rect.Top + mouse_rect.Bottom) / 2))
                        && 0.6 * ((double)mouse_rect.Width) < (double)rect.Width && (double)rect.Width < 1.4 * ((double)mouse_rect.Width))
                        y_sibling_list.Add(rect);
                }
                //画出sibling（暂时用于测试）
                Mat xy_dst = image1.Clone();
                foreach (Rectangle rect in x_sibling_list)
                {
                    CvInvoke.Rectangle(xy_dst, rect, new MCvScalar(255, 0, 0), 2);
                }
                foreach (Rectangle rect in y_sibling_list)
                {
                    CvInvoke.Rectangle(xy_dst, rect, new MCvScalar(0, 255, 0), 2);
                }
                CvInvoke.Circle(xy_dst, mouse_point, 8, new MCvScalar(0, 0, 255), 8);
                CvInvoke.Imshow("sibling_list", xy_dst);
                xy_dst.Save(Global.log_dir + "sibling_list" + ".jpg");
                //根据个数判断list/table
                if (x_sibling_list.Count >= 3 && y_sibling_list.Count >= 3)
                    return 3;
                else if (x_sibling_list.Count >= 3)
                    return 2;
                else if (y_sibling_list.Count >= 3)
                    return 1;
                else
                    return 0;
            }
            else
            {
                Debug.WriteLine("没有找到鼠标所在的Bounding Rectangle");
            }
            return 0;
        }

        /// <summary>
        /// 检查两个矩形是否x轴有c程度的重合
        /// c取0-1
        /// </summary>
        public static bool check_overlap_x(Rectangle rect1, Rectangle rect2, double c)
        {
            return ((rect2.Left <= rect1.Left && rect1.Left <= rect2.Right && (double)rect2.Right - (double)rect1.Left >= Math.Min((double)rect1.Width, (double)rect2.Width) * c)
                || (rect2.Left <= rect1.Right && rect1.Right <= rect2.Right && (double)rect1.Right - (double)rect2.Left >= Math.Min((double)rect1.Width, (double)rect2.Width) * c)
                || (rect1.Left <= rect2.Left && rect2.Left <= rect1.Right && (double)rect1.Right - (double)rect2.Left >= Math.Min((double)rect2.Width, (double)rect1.Width) * c)
                || (rect1.Left <= rect2.Right && rect2.Right <= rect1.Right && (double)rect2.Right - (double)rect1.Left >= Math.Min((double)rect2.Width, (double)rect1.Width) * c));
        }

        /// <summary>
        /// 检查两个矩形是否y轴有c程度的重合
        /// c取0-1
        /// </summary>
        public static bool check_overlap_y(Rectangle rect1, Rectangle rect2, double c)
        {
            return ((rect2.Top <= rect1.Top && rect1.Top <= rect2.Bottom && (double)rect2.Bottom - (double)rect1.Top >= Math.Min((double)rect1.Height, (double)rect2.Height) * c)
                || (rect2.Top <= rect1.Bottom && rect1.Bottom <= rect2.Bottom && (double)rect1.Bottom - (double)rect2.Top >= Math.Min((double)rect1.Height, (double)rect2.Height) * c)
                || (rect1.Top <= rect2.Top && rect2.Top <= rect1.Bottom && (double)rect1.Bottom - (double)rect2.Top >= Math.Min((double)rect2.Height, (double)rect1.Height) * c)
                || (rect1.Top <= rect2.Bottom && rect2.Bottom <= rect1.Bottom && (double)rect2.Bottom - (double)rect1.Top >= Math.Min((double)rect2.Height, (double)rect1.Height) * c));
        }
        /// <summary>
        /// 检查两条线某方向坐标是否近似对齐
        /// </summary>
        public static bool check_line_align(int line1, int line2)
        {
            const int threshold = 15;
            if (line1 > line2)
                return (line1 - line2 <= threshold);
            return (line2 - line1 <= threshold);
        }


        /// <summary>
        /// 检查两个矩形边界是否可以合并
        /// </summary>
        public static bool check_merge_rect(Rectangle rect1, Rectangle rect2)
        {
            const double c = 6;//todo修改参数
            //case0;具有包含关系的不合并
            if (rect1.Left > rect2.Left && rect1.Right < rect2.Right && rect1.Top > rect2.Top && rect1.Bottom < rect2.Bottom)
                return false;
            if (rect2.Left > rect1.Left && rect2.Right < rect1.Right && rect2.Top > rect1.Top && rect2.Bottom < rect1.Bottom)
                return false;
            //case1:垂直对齐有重合
            if (check_overlap_x(rect1, rect2, 0.5))
            {
                if (rect1.Top <= rect2.Top && ((double)rect2.Top - (double)rect1.Bottom <= Math.Min((double)rect1.Height, (double)rect2.Height) / c))
                    return true;
                else if (rect2.Top < rect1.Top && ((double)rect1.Top - (double)rect2.Bottom <= Math.Min((double)rect1.Height, (double)rect2.Height) / c))
                    return true;
            }
            //case2：水平对齐有重合
            if (check_overlap_y(rect1, rect2, 0.5))
            {
                if (rect1.Left <= rect2.Left && ((double)rect2.Left - (double)rect1.Right <= Math.Min((double)rect1.Width, (double)rect2.Width) / c))
                    return true;
                else if (rect2.Left < rect1.Left && ((double)rect1.Left - (double)rect2.Right <= Math.Min((double)rect1.Width, (double)rect2.Width) / c))
                    return true;
            }
            //否则不可以合并
            return false;
        }

        // <summary>
        /// 合并两个矩形
        /// </summary>
        public static Rectangle merge_rect(Rectangle rect1, Rectangle rect2)
        {
            int new_x = Math.Min(rect1.X, rect2.X);
            int new_y = Math.Min(rect1.Y, rect2.Y);
            int max_x = Math.Max(rect1.X + rect1.Width, rect2.X + rect2.Width);
            int max_y = Math.Max(rect1.Y + rect1.Height, rect2.Y + rect2.Height);
            int new_width = max_x - new_x;
            int new_height = max_y - new_y;
            Rectangle res = new Rectangle(new_x, new_y, new_width, new_height);
            return res;
        }

    }
}
