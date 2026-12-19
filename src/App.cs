using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Pocherk
{
    internal sealed class Paper : FrameworkElement
    {
        internal Manuscript Page;
        internal List<int> Rows;
        readonly ScrollViewer scroll;
        static readonly Pen rule = new Pen(new SolidColorBrush(Color.FromRgb(230,236,244)), .9);
        double measured = -1;
        internal Paper(ScrollViewer parent)
        {
            scroll = parent;
            ClipToBounds = true;
            scroll.ScrollChanged += delegate { InvalidateVisual(); };
        }
        internal void ShowPage(Manuscript page)
        {
            Page = page;
            measured = -1;
            scroll.ScrollToTop();
            InvalidateMeasure();
            InvalidateVisual();
        }
        protected override Size MeasureOverride(Size available)
        {
            double width = double.IsInfinity(available.Width) ? 500 : available.Width;
            if (measured != width)
            {
                measured = width;
                Rows = Page == null ? new List<int>{0} : Page.Wrap(Math.Max(60, width-58));
            }
            return new Size(width, (Rows.Count-1)*Ink.Line + 34);
        }
        internal static void WritePng(Stream output, Manuscript page, List<int> rows, double width)
        {
            double height = (rows.Count-1)*Ink.Line + 34;
            double scale = Math.Min(2, Math.Min(16000 / height, Math.Sqrt(24000000 / (width * height))));
            if (scale < 1 || width*scale > 16000)
                throw new InvalidOperationException("Слишком большой лист для одного PNG. Сохраните текст по частям.");
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.PushTransform(new ScaleTransform(scale,scale));
                dc.DrawRectangle(Brushes.White, null, new Rect(0,0,width+1,height+1));
                for (int i = 0; i+1 < rows.Count; i++)
                {
                    double y = 47 + i*Ink.Line;
                    dc.DrawLine(rule,new Point(15,y+3.5),new Point(width-15,y+3.5));
                    Ink.Row(dc,page,rows[i],rows[i+1],29,y,null);
                }
                dc.Pop();
            }
            var bmp = new RenderTargetBitmap((int)Math.Ceiling(width*scale), (int)Math.Ceiling(height*scale),
                                             96,96,PixelFormats.Pbgra32);
            bmp.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bmp));
            encoder.Save(output);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double top = scroll.VerticalOffset;
            double height = Math.Max(scroll.ViewportHeight,ActualHeight);
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,ActualWidth,height));
            int first = Math.Max(0,(int)(top/Ink.Line)-1);
            int end = (int)((top+scroll.ViewportHeight)/Ink.Line)+2;
            for (int i = first; i < end; i++)
            {
                double y = 47 + i*Ink.Line;
                if (y+4 < height)
                    dc.DrawLine(rule,new Point(15,y+3.5),new Point(ActualWidth-15,y+3.5));
                if (Page != null && i+1 < Rows.Count)
                    Ink.Row(dc, Page, Rows[i], Rows[i+1], 29, y, null);
            }
        }
    }

    internal sealed class MainWindow : Window
    {
        internal readonly Grid Root;
        internal readonly TextBox Editor;
        internal readonly Paper Paper;
        internal readonly UniformGrid Samples;
        internal readonly Button Make;
        CancellationTokenSource pending;
        Hand selected;
        readonly Random seed = new Random();

        T Find<T>(string name) where T:FrameworkElement { return (T)Root.FindName(name); }

        internal MainWindow()
        {
            Title = "Почерк";
            FontFamily = new FontFamily("Segoe UI");
            WindowState = WindowState.Maximized;
            MinWidth = 620;
            MinHeight = 460;
            Width = 1100;
            Height = 720;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            using (Stream xaml = Assembly.GetExecutingAssembly().GetManifestResourceStream("Window.xaml"))
                Root = (Grid)XamlReader.Load(xaml);
            Content = Root;
            Samples = Find<UniformGrid>("Samples");
            Make = Find<Button>("Make");
            Editor = Find<TextBox>("Editor");
            var hint = Find<TextBlock>("Hint");
            var scroll = Find<ScrollViewer>("Result");
            Paper = new Paper(scroll);
            scroll.Content = Paper;
            AutomationProperties.SetName(Editor, "Исходный текст");
            AutomationProperties.SetName(scroll, "Рукописный текст");
            Hand.Load();
            foreach (Hand hand in Hand.All)
            {
                var button = new RadioButton { Style = (Style)Root.Resources["Sample"], GroupName="hands" };
                AutomationProperties.SetName(button, hand.Name);
                DrawingGroup word = new DrawingGroup();
                var text = new Manuscript(hand,"Привет",45,CancellationToken.None);
                var brush = new SolidColorBrush();
                System.Windows.Data.BindingOperations.SetBinding(brush, SolidColorBrush.ColorProperty,
                    new System.Windows.Data.Binding("Foreground.Color"){ Source=button });
                using (var dc = word.Open()) Ink.Row(dc,text,0,text.Marks.Count,0,0,brush);
                button.Content = new Image { Source = new DrawingImage(word), Stretch=Stretch.Uniform,
                    MaxHeight=31, MaxWidth=106, IsHitTestVisible=false };
                button.Checked += delegate { selected = hand; };
                Samples.Children.Add(button);
            }
            ((RadioButton)Samples.Children[0]).IsChecked = true;
            Editor.TextChanged += delegate { hint.Visibility = Editor.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            Make.Click += delegate { Generate(); };
            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (Keyboard.Modifiers != ModifierKeys.Control) return;
                if (e.Key == Key.S && Paper.Page != null && Paper.Page.Marks.Count > 0 && pending == null)
                {
                    e.Handled = true;
                    SaveImage();
                }
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    Generate();
                }
            };
            Loaded += delegate { Editor.Focus(); };
            Closed += delegate { if (pending != null) pending.Cancel(); };
            SizeChanged += delegate
            {
                bool compact = ActualWidth < 935;
                Samples.Columns = compact ? 4 : 8;
                Samples.Height = compact ? Math.Min(212, ActualHeight*.37) : 120;
                Make.Width = compact ? 108 : 146;
                Make.Margin = new Thickness(compact ? 8 : 18,0,0,0);
                Find<Grid>("Body").Margin = compact ? new Thickness(12) : new Thickness(26,20,26,26);
            };
        }

        void SaveImage()
        {
            var picker = new SaveFileDialog { FileName = "Почерк", DefaultExt = ".png", Filter = "PNG (*.png)|*.png" };
            if (picker.ShowDialog(this) != true) return;
            try
            {
                // Finish rendering before opening the user's destination for writing.
                using (var buffer = new MemoryStream())
                {
                    Paper.WritePng(buffer, Paper.Page, Paper.Rows, Paper.ActualWidth);
                    using (Stream file = picker.OpenFile()) buffer.WriteTo(file);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,ex.Message,"Не удалось сохранить PNG",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        }

        async void Generate()
        {
            if (pending != null) pending.Cancel();
            var job = pending = new CancellationTokenSource();
            var hand = selected;
            string input = Editor.Text;
            int variation = seed.Next();
            try
            {
                var page = await Task.Run(() => new Manuscript(hand,input,variation,job.Token),job.Token);
                if (!job.IsCancellationRequested) Paper.ShowPage(page);
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (pending == job) pending = null;
                job.Dispose();
            }
        }

        [STAThread]
        public static void Main()
        {
            var app = new Application();
            app.Run(new MainWindow());
        }
    }
}
