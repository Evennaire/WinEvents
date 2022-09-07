//using Emgu.CV;
//using Emgu.CV.CvEnum;
//using Emgu.CV.Structure;
//using Emgu.CV.Util;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Drawing;
using Microsoft.ML.OnnxRuntime;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using Microsoft.ML.OnnxRuntime.Tensors;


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
            //1.找bounding rectangle
            // Load image and preprosses
            int height = 640;
            int width = 640;
            Image img = Image.FromFile(image_path);
            Image resized_image = FixedSize(img, height, width);
            Bitmap bitmap = MakeGrayscale((Bitmap)resized_image);
            //bitmap.Save(Global.log_dir +"grayscale.jpg", System.Drawing.Imaging.ImageFormat.Bmp);  
            Tensor<float> input = ConvertImageToFloatTensor(bitmap);
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("images", input)
            };

            // load model and inference
            string modelFilePath = "../../best.onnx";
            var session = new InferenceSession(modelFilePath);
            IDisposableReadOnlyCollection<DisposableNamedOnnxValue> results = session.Run(inputs);

            // process result
            var resultsArray = results.ToArray();
            var res = resultsArray[0].AsEnumerable<float>().ToArray();
            int res_len = 7;
            int box_num = res.Length / res_len;

            List<float> boxes = new List<float>();
            List<int> labels = new List<int>();
            List<float> confidences = new List<float>();

            for (int i = 0; i < box_num; i++) {
                boxes.Add(res[i * res_len + 1]);
                boxes.Add(res[i * res_len + 2]);
                boxes.Add(res[i * res_len + 3]);
                boxes.Add(res[i * res_len + 4]);
                labels.Add((int)res[i * res_len + 5]);
                confidences.Add(res[i * res_len + 6]);
            }

            var predictions = new List<Prediction>();
            var minConfidence = 0.0f;
            for (int i = 0; i < boxes.Count - 4; i += 4) {
                var index = i / 4;
                if (confidences[index] >= minConfidence) {
                    predictions.Add(new Prediction {
                        Box = scale_coords(new Box(boxes[i], boxes[i + 1], boxes[i + 2], boxes[i + 3]), img.Width, img.Height, width, height),
                        Label = LabelMap.Labels[labels[index]],
                        Confidence = confidences[index]
                    });
                }
            }

            //draw bounding box result
            Font font = new Font("Arial", 12f, FontStyle.Regular);
            using (var g = Graphics.FromImage(img)) {
                Console.WriteLine("begin drawing");
                foreach (var p in predictions) {
                    
                    int top = (int)(p.Box.Ymin); 
                    int left = (int)(p.Box.Xmin);
                    int bottom = (int)(p.Box.Ymax);
                    int right = (int)(p.Box.Xmax);
                    Console.WriteLine(top + ", " + left);
                    //绘制目标位置
                    g.DrawRectangle(new System.Drawing.Pen(Color.Red, 3),
                        new System.Drawing.Rectangle(left, top, right - left, bottom - top));
                    //绘制目标分类与置信分值
                    g.DrawString($"{p.Label}, {p.Confidence:0.00}", font, new SolidBrush(Color.Black), new PointF(p.Box.Xmin, p.Box.Ymin));

                }

                img.Save(Global.log_dir + "output.jpg");
            }

            //2.尝试判断list/table
            //找到鼠标所在的最小矩形
            Rectangle mouse_rect = new Rectangle(0, 0, 0, 0);
            bool found = false;
            foreach (var p in predictions) {
                Rectangle rect = Rectangle.FromLTRB((int)p.Box.Xmin, (int)p.Box.Ymin, (int)p.Box.Xmax, (int)p.Box.Ymax);
                if (rect.Contains(mouse_x,mouse_y) && (mouse_rect.Width > rect.Width || mouse_rect.Width == 0)){
                    mouse_rect = rect;
                    found = true;
                }
            }

            if (found)
            {
                //找所有x/y方向sibling
                List<Rectangle> x_sibling_list = new List<Rectangle>();
                List<Rectangle> y_sibling_list = new List<Rectangle>();
                foreach (var p in predictions) {
                    Rectangle rect = Rectangle.FromLTRB((int)p.Box.Xmin, (int)p.Box.Ymin, (int)p.Box.Xmax, (int)p.Box.Ymax);
                    //垂直方向（x方向重叠）的sibling
                    if (check_overlap_x(rect, mouse_rect, 0.8)
                        && (check_line_align(rect.Left, mouse_rect.Left) || check_line_align(rect.Right, mouse_rect.Right) || check_line_align((rect.Left + rect.Right) / 2, (mouse_rect.Left + mouse_rect.Right) / 2))
                        && (length_equal((double)mouse_rect.Height,(double)rect.Height,0.2)|| length_equal((double)mouse_rect.Width,(double)rect.Width, 0.2)))
                            x_sibling_list.Add(rect);
                    //水平方向（y方向重叠）的sibling
                    if (check_overlap_y(rect, mouse_rect, 0.8)
                        && (check_line_align(rect.Top, mouse_rect.Top) || check_line_align(rect.Bottom, mouse_rect.Bottom) || check_line_align((rect.Top + rect.Bottom) / 2, (mouse_rect.Top + mouse_rect.Bottom) / 2))
                        && (length_equal((double)mouse_rect.Height,(double)rect.Height,0.2)|| length_equal((double)mouse_rect.Width,(double)rect.Width, 0.2)))
                            y_sibling_list.Add(rect);
                }       
                //计算index
                x_sibling_list.Sort((x, y) =>
                {
                    return x.Top.CompareTo(y.Top);
                });
                y_sibling_list.Sort((x, y) =>
                {
                    return x.Left.CompareTo(y.Left);
                });
                int index_x = x_sibling_list.IndexOf(mouse_rect);
                int index_y = y_sibling_list.IndexOf(mouse_rect);
                //画出sibling（暂时用于测试）
                using (var g = Graphics.FromImage(img)) {
                    foreach (Rectangle rect in x_sibling_list){
                         g.DrawRectangle(new System.Drawing.Pen(Color.Blue, 3), rect);
                    }
                    foreach (Rectangle rect in y_sibling_list){
                        g.DrawRectangle(new System.Drawing.Pen(Color.Green, 3), rect);
                    }
                    //标记点击位置
                    g.DrawEllipse(new System.Drawing.Pen(Color.Yellow, 3), Rectangle.FromLTRB(mouse_x-2, mouse_y-2, mouse_x+2, mouse_y+2));
                    g.DrawRectangle(new System.Drawing.Pen(Color.Yellow, 3), mouse_rect);
                    //标记list的index
                    g.DrawString("vertical:"+index_x.ToString()+" , horizontal:"+index_y.ToString(), font, new SolidBrush(Color.Yellow), new PointF(mouse_rect.Right,mouse_rect.Top));
                    img.Save(Global.log_dir + "sibling_list.jpg");
                }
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
            else{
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
        private static bool check_overlap_y(Rectangle rect1, Rectangle rect2, double c)
        {
            return ((rect2.Top <= rect1.Top && rect1.Top <= rect2.Bottom && (double)rect2.Bottom - (double)rect1.Top >= Math.Min((double)rect1.Height, (double)rect2.Height) * c)
                || (rect2.Top <= rect1.Bottom && rect1.Bottom <= rect2.Bottom && (double)rect1.Bottom - (double)rect2.Top >= Math.Min((double)rect1.Height, (double)rect2.Height) * c)
                || (rect1.Top <= rect2.Top && rect2.Top <= rect1.Bottom && (double)rect1.Bottom - (double)rect2.Top >= Math.Min((double)rect2.Height, (double)rect1.Height) * c)
                || (rect1.Top <= rect2.Bottom && rect2.Bottom <= rect1.Bottom && (double)rect2.Bottom - (double)rect1.Top >= Math.Min((double)rect2.Height, (double)rect1.Height) * c));
        }


        /// <summary>
        /// 检查两条线某方向坐标是否近似对齐
        /// </summary>
        private static bool check_line_align(int line1, int line2)
        {
            const int threshold = 15;
            if (line1 > line2)
                return (line1 - line2 <= threshold);
            return (line2 - line1 <= threshold);
        }


        /// <summary>
        /// 检查两边是否c程度的近似长度相等
        /// </summary>
        private static bool length_equal(double line1, double line2, double c){
            return ((1-c)*line1 < line2 && line2 < (1+c)*line1);
        }


        /// <summary>
        ///  convert an image into grayscale
        /// </summary>
        public static Bitmap MakeGrayscale(Bitmap original)
        {
            // You need to create a new bitmap with size the same as image original, 
            // then create a color matrix and convert a color image to grayscale with C#.
            Bitmap newBmp = new Bitmap(original.Width, original.Height);
            Graphics g = Graphics.FromImage(newBmp);
            ColorMatrix colorMatrix = new ColorMatrix(
               new float[][]
               {
                   new float[] {.3f, .3f, .3f, 0, 0},
                   new float[] {.59f, .59f, .59f, 0, 0},
                   new float[] {.11f, .11f, .11f, 0, 0},
                   new float[] {0, 0, 0, 1, 0},
                   new float[] {0, 0, 0, 0, 1}
               });
            ImageAttributes img = new ImageAttributes();
            img.SetColorMatrix(colorMatrix);
            g.DrawImage(original, new Rectangle(0, 0, original.Width, original.Height), 0, 0, original.Width, original.Height, GraphicsUnit.Pixel, img);
            g.Dispose();
            return newBmp;
        }


        public class Box {
            public Box(float xMin, float yMin, float xMax, float yMax) {
                Xmin = xMin;
                Ymin = yMin;
                Xmax = xMax;
                Ymax = yMax;
            }
            public float Xmin { set; get; }
            public float Xmax { set; get; }
            public float Ymin { set; get; }
            public float Ymax { set; get; }
        }

        public class Prediction {
            public Box Box { set; get; }
            public string Label { set; get; }
            public float Confidence { set; get; }
        }

        public static class LabelMap {
            static LabelMap() {
                Labels = new string[]
                {
                    "item",
                };
            }
            public static string[] Labels { set; get; }
        }


        public static Tensor<float> ConvertImageToFloatTensor(Bitmap image) {
            // Create the Tensor with the appropiate dimensions  for the NN
            Tensor<float> data = new DenseTensor<float>(new[] { 1, 3, image.Width, image.Height });

            // Iterate over the bitmap width and height and copy each pixel
            for (int x = 0; x < image.Width; x++) {
                for (int y = 0; y < image.Height; y++) {
                    Color color = image.GetPixel(x, y);

                    data[0, 0, y, x] = color.R / (float)255.0;
                    data[0, 1, y, x] = color.G / (float)255.0;
                    data[0, 2, y, x] = color.B / (float)255.0;
                }
            }

            return data;
        }


        public static Image FixedSize(Image imgPhoto, int Width, int Height) {
            int sourceWidth = imgPhoto.Width;
            int sourceHeight = imgPhoto.Height;
            int sourceX = 0;
            int sourceY = 0;
            int destX = 0;
            int destY = 0;

            float nPercent = 0;
            float nPercentW = 0;
            float nPercentH = 0;

            nPercentW = ((float)Width / (float)sourceWidth);
            nPercentH = ((float)Height / (float)sourceHeight);
            if (nPercentH < nPercentW) {
                nPercent = nPercentH;
                destX = System.Convert.ToInt16((Width -
                              (sourceWidth * nPercent)) / 2);
            } else {
                nPercent = nPercentW;
                destY = System.Convert.ToInt16((Height -
                              (sourceHeight * nPercent)) / 2);
            }

            int destWidth = (int)(sourceWidth * nPercent);
            int destHeight = (int)(sourceHeight * nPercent);

            Bitmap bmPhoto = new Bitmap(Width, Height,
                              PixelFormat.Format24bppRgb);
            bmPhoto.SetResolution(imgPhoto.HorizontalResolution,
                             imgPhoto.VerticalResolution);

            Graphics grPhoto = Graphics.FromImage(bmPhoto);
            grPhoto.Clear(Color.White);
            grPhoto.InterpolationMode =
                    InterpolationMode.HighQualityBicubic;

            grPhoto.DrawImage(imgPhoto,
                new Rectangle(destX, destY, destWidth, destHeight),
                new Rectangle(sourceX, sourceY, sourceWidth, sourceHeight),
                GraphicsUnit.Pixel);

            grPhoto.Dispose();
            return bmPhoto;
        }


        /// <summary>
        /// Rescale coords from img1_shape (640x640) to img0_shape (original)
        /// </summary>
        public static Box scale_coords(Box origBox, float origWidth, float origHeight, float newWidth, float newHeight) {
            float Xmin_new = 0;
            float Ymin_new = 0;
            float Xmax_new = 0;
            float Ymax_new = 0;
            if (origHeight < origWidth) {
                float scale = origWidth / newWidth;
                float pad = (newHeight - origHeight / scale) / 2;
                Ymin_new = (origBox.Ymin - pad) * scale;
                Ymax_new = (origBox.Ymax - pad) * scale;
                Xmin_new = origBox.Xmin * scale;
                Xmax_new = origBox.Xmax * scale;
            } else {
                float scale = origHeight / newHeight;
                float pad = (newWidth - origWidth / scale) / 2;
                Xmin_new = (origBox.Xmin - pad) * scale;
                Xmax_new = (origBox.Xmax - pad) * scale;
                Ymin_new = origBox.Ymin;
                Ymax_new = origBox.Ymax;
            }
            return new Box(Xmin_new, Ymin_new, Xmax_new, Ymax_new);
        }


    }
}
