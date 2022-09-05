using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace WinEvents
{
    public class ImageRecognition
    {
        //文件夹列表项
        static JObject merge_rule1 = new JObject {
            {"type","horizontal"},
            {"rect1",new JObject{{"min",0.92},{"max",1.87}}},
            {"rect2",new JObject{{"min",0.06},{"max",1.64}}},
            {"rect12",new JObject{{"min",0.06},{"max",2.18}}},
            {"gapx",new JObject{{"min",0.09},{"max",0.63}}},
            {"gapy",new JObject{{"min",0.81},{"max",1.08}}},
        };
         //桌面图标
        static JObject merge_rule2 = new JObject {
            {"type","vertical"},
            {"rect1",new JObject{{"min",0.82},{"max",1.43}}},
            {"rect2",new JObject{{"min",0.20},{"max",1.57}}},
            {"rect12",new JObject{{"min",0.49},{"max",3.29}}},
            {"gapx",new JObject{{"min",0.67},{"max",1.54}}},
            {"gapy",new JObject{{"min",0.00},{"max",0.11}}},
        };
        static JArray merge_rules = new JArray {merge_rule1, merge_rule2};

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
            Mat image1 = CvInvoke.Imread(image_path);
            //1.图像处理，初步找Bouding Rectangle
            List<Rectangle> rect_list = image2rect(image1);

            //2.规则库合并Bouding Rectangle
            //遍历规则库
            for (int k=0; k < merge_rules.Count; k++){
                List<Rectangle> merged_list = new List<Rectangle>(); //该规则的合并结果
                for(int i = 0; i < rect_list.Count; i++){
                    for(int j =0; j<rect_list.Count; j++){
                        //1.矩形两两检查合并
                        Rectangle rect1 = rect_list[i];
                        Rectangle rect2 = rect_list[j];
                        double cur_rect1 = ((double)rect1.Height)/((double)rect1.Width);
                        double cur_rect2 = ((double)rect2.Height)/((double)rect2.Width);
                        double cur_rect12 = ((double)rect1.Width)/((double)rect2.Width);
                        double error_range = 0.1;
                        //检查长宽比
                        if(!check_in_range(cur_rect1, (JObject)merge_rules[k]["rect1"], error_range))
                            continue;
                        if(!check_in_range(cur_rect2, (JObject)merge_rules[k]["rect2"], error_range))
                            continue;
                        if(!check_in_range(cur_rect12, (JObject)merge_rules[k]["rect12"], error_range))
                            continue;
                        //检查间隔
                        if(merge_rules[k]["type"].ToString() == "horizontal"){
                            if(rect1.Right <= rect2.Left){
                                double cur_gapx = ((double)rect2.Left-(double)rect1.Right)/((double)rect1.Width);
                                double cur_gapy = ((double)rect2.Bottom-(double)rect1.Top)/((double)rect1.Height);
                                if(check_in_range(cur_gapx, (JObject)merge_rules[k]["gapx"],error_range) && check_in_range(cur_gapy, (JObject)merge_rules[k]["gapy"],error_range)){
                                    Rectangle new_rect = merge_rect(rect1,rect2);
                                    merged_list.Add(new_rect);
                                }
                            }
                        }
                        else if(merge_rules[k]["type"].ToString() == "vertical"){
                            if(rect1.Bottom <= rect2.Top){
                                double cur_gapx = ((double)rect2.Right-(double)rect1.Left)/((double)rect1.Width);
                                double cur_gapy = ((double)rect2.Top-(double)rect1.Bottom)/((double)rect1.Height);
                                if(check_in_range(cur_gapx, (JObject)merge_rules[k]["gapx"],error_range) && check_in_range(cur_gapy, (JObject)merge_rules[k]["gapy"],error_range)){
                                    Rectangle new_rect = merge_rect(rect1,rect2);
                                    merged_list.Add(new_rect);
                                }
                            }
                        }
                    }
                }
                //画图检查
                Mat merged_dst = image1.Clone();
                foreach (Rectangle rect in merged_list)
                {
                   CvInvoke.Rectangle(merged_dst, rect, new MCvScalar(0, 0, 255), 2);
                }
                CvInvoke.Circle(merged_dst, mouse_point, 8, new MCvScalar(0, 0, 255), 8);
                CvInvoke.Imshow("merged_" +k.ToString(), merged_dst);
                merged_dst.Save(Global.log_dir + "merged_" +k.ToString()+ ".jpg"); //保存在log里

                //3.针对每个规则，判断list/table
                int type = check_list_in_this_rule(merged_list, mouse_point, image1, k);
                Debug.WriteLine("rule:"+k.ToString()+", type:"+type.ToString());
            }
            return 0;
        }

        /// <summary>
        /// 图像处理，初步找Bouding Rectangle
        /// </summary>
        public static List<Rectangle> image2rect(Mat image1)
        {
            Mat dst = image1.Clone();
            Mat image0 = image1.Clone();
            // 转为灰度
            Mat image2 = new Mat();
            CvInvoke.CvtColor(image0.Clone(), image2, ColorConversion.Bgr2Gray);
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
            List<Rectangle> rect_list= new List<Rectangle>(); //待合并的长方形队列
            for (int i = 0; i < contours.Size; i++)
            {
                Rectangle rect = CvInvoke.BoundingRectangle(contours[i]);   //外接矩形
                rect_list.Add(rect);
                int width = rect.Width;
                int height = rect.Height;
                CvInvoke.Rectangle(dst, rect, new MCvScalar(0, 0, 255), 2);
            }
            CvInvoke.Imshow("bounding rectangle", dst);
            dst.Save(Global.log_dir + "BoundingRectangle" + ".jpg"); //保存在log里
            return rect_list;
        }


        
        /// <summary>
        /// 针对第rule_order个规则合并的所有矩形，判断是否为list/table
        /// </summary>
        public static int check_list_in_this_rule(List<Rectangle> merged_list, Point mouse_point, Mat original_image, int rule_order){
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
                Mat xy_dst = original_image.Clone();
                foreach (Rectangle rect in x_sibling_list)
                {
                    CvInvoke.Rectangle(xy_dst, rect, new MCvScalar(255, 0, 0), 2);
                }
                foreach (Rectangle rect in y_sibling_list)
                {
                    CvInvoke.Rectangle(xy_dst, rect, new MCvScalar(0, 255, 0), 2);
                }
                CvInvoke.Circle(xy_dst, mouse_point, 8, new MCvScalar(0, 0, 255), 8);
                CvInvoke.Imshow("sibling_" + rule_order.ToString(), xy_dst);
                xy_dst.Save(Global.log_dir + "sibling_" + rule_order.ToString() + ".jpg");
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

        /// <summary>
        /// 某个比值是否近似在规定范围内(误差为error_range)
        /// </summary>
        public static bool check_in_range(double value, JObject range, double error_range){
            double approx_max = (1.0+error_range) * (double)range["max"];
            double approx_min = (1.0-error_range) * (double)range["min"];
            return (approx_min<=value && value<=approx_max);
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
