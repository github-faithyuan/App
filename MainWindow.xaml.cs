using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Dispatching;

namespace App
{
    public sealed partial class MainWindow
    {
        private Canvas _canvas;

        private DispatcherTimer _autoAddTimer;

        private readonly ConcurrentQueue<StackPanel> _linePanels = new ConcurrentQueue<StackPanel>();

        private readonly Random _random = new Random();


        public MainWindow()
        {
            InitializeComponent();
            Init();
        }


        private void Init()
        {
            _canvas = new Canvas()
            {
                Name = "canvas",
                Background = new SolidColorBrush(Colors.Black),

                VerticalAlignment = VerticalAlignment.Bottom, // 底部对齐
                HorizontalAlignment = HorizontalAlignment.Left,

            };

            Root.Children.Add(_canvas);
            StartAdding();


        }

        private void StartAdding()
        {
            while (true)
            {
                Debug.WriteLine("?");

                Debug.WriteLine("动画时间：");
                string t = Console.ReadLine();
                Debug.WriteLine("坐标X");
                string x = Console.ReadLine();
                Debug.WriteLine("坐标Y");
                string y = Console.ReadLine();

                var stackPanel = CreateLinePanel();
                AddLinePanelWithAnimation(stackPanel);
            }
        }


        private StackPanel CreateLinePanel()
        {
            return new StackPanel()
            {
                Name = $"StackPanel",
                Background = new SolidColorBrush(Colors.Gray),
                Orientation = Orientation.Horizontal,
                CornerRadius = new CornerRadius(5),
                Margin = new Thickness(0, 5, 0, 5),
                VerticalAlignment = VerticalAlignment.Center,
            };
        }

        private string _text = "";

        private async Task AddLinePanelWithAnimation(StackPanel linePanel)
        {
            #region 模拟一条弹幕

            // 创建子元素

            _text = _text + 5.ToString();

            var textBlock = new TextBlock()
            {
                Name = $"textBlock",
                Text = _text,
                FontSize = 16,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            string expectedPath = Path.Combine(AppContext.BaseDirectory, "Assets", "default005.png");
            var uri = new Uri($"file:///{expectedPath}");
            var bitmapImage = new BitmapImage(uri);

            var image = new Image()
            {
                Width = 24,
                Height = 24,
                Source = bitmapImage
            };

            #endregion


            linePanel.Children.Add(textBlock);
            linePanel.Children.Add(image);

            // 先临时把子项加入视觉树，然后强制一次布局以获得可靠的 ActualHeight
            _canvas.Children.Add(linePanel);
            // 强制布局，使 ActualHeight 可用（尽量使用 UpdateLayout 而不是依赖 Measure 结果）
            try
            {
                _canvas.UpdateLayout();
            }
            catch { /* 忽略异常，尽力刷新布局 */ }

            // 使用加入视觉树后的实际高度作为移动距离，并包含 Margin 的上下间距
            double newPanelHeight = linePanel.ActualHeight;

            // 确保 RenderTransform 存在并设置初始 Y 为高度（从下方进入）
            if (!(linePanel.RenderTransform is TranslateTransform))
            {
                linePanel.RenderTransform = new TranslateTransform { Y = newPanelHeight };
            }
            else
            {
                ((TranslateTransform)linePanel.RenderTransform).Y = newPanelHeight;
            }

            // 新面板进入动画
            var enterDuration = TimeSpan.FromSeconds(0.5);
            var enterStoryboard = new Storyboard();

            var moveAnimation = new DoubleAnimation
            {
                From = newPanelHeight,
                To = 0,
                Duration = enterDuration,
                EasingFunction = new ExponentialEase
                {
                    EasingMode = EasingMode.EaseOut,
                    Exponent = 4
                }
            };
            Storyboard.SetTarget(moveAnimation, linePanel.RenderTransform);
            Storyboard.SetTargetProperty(moveAnimation, "Y");
            enterStoryboard.Children.Add(moveAnimation);
            enterStoryboard.Begin();

            // 1) 更新所有已存在的 linepanel：向上平移 newPanelHeight（不停止它们当前动画，新增一个并行动画）
            if (!_linePanels.IsEmpty)
            {
                foreach (var stackPanel in _linePanels)
                {
                    if (stackPanel != linePanel)
                    {

                        var currentTransform = (TranslateTransform)stackPanel.RenderTransform;
                        double currentY = currentTransform.Y;

                        double targetY = currentY - 24; // 向上移动（一次）

                        var shiftStoryboard = new Storyboard();
                        var shiftAnim = new DoubleAnimation
                        {
                            From = currentY,
                            To = targetY/2,
                            Duration = enterDuration,
                            EasingFunction = new ExponentialEase
                            {
                                EasingMode = EasingMode.EaseOut,
                                Exponent = 4
                            }
                        };
                        Storyboard.SetTarget(shiftAnim, stackPanel.RenderTransform);
                        Storyboard.SetTargetProperty(shiftAnim, "Y");
                        shiftStoryboard.Children.Add(shiftAnim);
                        shiftStoryboard.Begin();
                    }
                }
            }
        }
    }
}