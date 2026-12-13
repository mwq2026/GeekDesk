using GeekDesk.Constant;
using GeekDesk.MyThread;
using System;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GeekDesk.Util
{

    enum HideType
    {
        TOP_SHOW = 1,
        LEFT_SHOW = 2,
        RIGHT_SHOW = 3,
        TOP_HIDE = 4,
        LEFT_HIDE = 5,
        RIGHT_HIDE = 6
    }


    public class MarginHide
    {
        private static Window window;//定义使用该方法的窗体

        private static readonly int hideTime = 65;
        private static readonly int showTime = 15;

        private static int animalTime;

        private static readonly int fadeHideTime = 50;
        private static readonly int fadeShowTime = 50;
        private static readonly int taskTime = 200;

        public static readonly int shadowWidth = 20;

        public static bool ON_HIDE = false;

        private static double showMarginWidth = 1;

        public static bool IS_HIDE = false;

        private static System.Windows.Forms.Timer timer = null;
        private static HideType hiddenType;
        private static double expandedLeft;
        private static double expandedTop;
        private static int animationVersion;
        private static int waitHideVersion;
        private const double hiddenEdgeHitWidth = 8;

        public static void ReadyHide(Window window)
        {
            MarginHide.window = window;
        }


        /// <summary>
        /// 窗体是否贴边
        /// </summary>
        /// <returns></returns>
        public static bool IsMargin()
        {
            double screenLeft = SystemParameters.VirtualScreenLeft;
            double screenTop = SystemParameters.VirtualScreenTop;
            double screenRight = screenLeft + SystemParameters.VirtualScreenWidth;

            double windowWidth = window.ActualWidth > 0 ? window.ActualWidth : window.Width;

            double windowTop = window.Top;
            double windowLeft = window.Left;

            //窗体是否贴边
            return (windowLeft <= screenLeft
                || windowTop <= screenTop
                || windowLeft + windowWidth >= screenRight);
        }



        #region 窗体贴边隐藏功能
        private static void HideWindow(object o, EventArgs e)
        {
            if (window == null
                || !window.IsLoaded
                || RunTimeStatus.MARGIN_HIDE_AND_OTHER_SHOW
                || RunTimeStatus.LOCK_APP_PANEL) return;

            // 正在执行常规关闭淡出动画时，不要抢先触发贴边隐藏
            if (MainWindow.appData != null
                && MainWindow.appData.AppConfig.AppAnimation
                && MainWindow.appData.AppConfig.IsShow == false
                && !IS_HIDE)
            {
                return;
            }

            double screenLeft = SystemParameters.VirtualScreenLeft;
            double screenTop = SystemParameters.VirtualScreenTop;
            double screenRight = screenLeft + SystemParameters.VirtualScreenWidth;

            double windowHeight = window.ActualHeight > 0 ? window.ActualHeight : window.Height;
            double windowWidth = window.ActualWidth > 0 ? window.ActualWidth : window.Width;

            double windowTop = window.Top;
            double windowLeft = window.Left;

            //获取鼠标位置
            bool mouseInWindow = CommonCode.MouseInWindow(window);

            //鼠标不在窗口上
            if (!mouseInWindow && !IS_HIDE && window.Visibility == Visibility.Visible)
            {
                expandedLeft = windowLeft;
                expandedTop = windowTop;

                //上方隐藏条件
                if (windowTop <= screenTop)
                {
                    IS_HIDE = true;
                    hiddenType = HideType.TOP_HIDE;
                    //FadeAnimation(1, 0);
                    HideAnimation(windowTop, screenTop - windowHeight + showMarginWidth, Window.TopProperty, HideType.TOP_HIDE);
                    return;
                }
                //左侧隐藏条件
                if (windowLeft <= screenLeft)
                {
                    IS_HIDE = true;
                    hiddenType = HideType.LEFT_HIDE;
                    //FadeAnimation(1, 0);
                    HideAnimation(windowLeft, screenLeft - windowWidth + showMarginWidth, Window.LeftProperty, HideType.LEFT_HIDE);
                    return;
                }
                //右侧隐藏条件
                if (windowLeft + windowWidth >= screenRight)
                {
                    IS_HIDE = true;
                    hiddenType = HideType.RIGHT_HIDE;
                    //FadeAnimation(1, 0);
                    HideAnimation(windowLeft, screenRight - showMarginWidth, Window.LeftProperty, HideType.RIGHT_HIDE);
                    return;
                }
            }
            else if (IS_HIDE && IsMouseOverHiddenEdge())
            {
                RestoreFromMarginHide(true);
            }

        }
        #endregion

        private static bool IsMouseOverHiddenEdge()
        {
            if (!CommonCode.TryGetMousePositionInWindow(window, out System.Windows.Point mouse)) return false;

            double width = window.ActualWidth > 0 ? window.ActualWidth : window.Width;
            double height = window.ActualHeight > 0 ? window.ActualHeight : window.Height;
            if (double.IsNaN(width) || double.IsNaN(height)) return false;

            bool mouseInVerticalRange = mouse.Y >= -hiddenEdgeHitWidth
                && mouse.Y <= height + hiddenEdgeHitWidth;
            bool mouseInHorizontalRange = mouse.X >= -hiddenEdgeHitWidth
                && mouse.X <= width + hiddenEdgeHitWidth;

            switch (hiddenType)
            {
                case HideType.TOP_HIDE:
                    return mouseInHorizontalRange
                        && mouse.Y >= height - showMarginWidth - hiddenEdgeHitWidth
                        && mouse.Y <= height + hiddenEdgeHitWidth;
                case HideType.LEFT_HIDE:
                    return mouseInVerticalRange
                        && mouse.X >= width - showMarginWidth - hiddenEdgeHitWidth
                        && mouse.X <= width + hiddenEdgeHitWidth;
                case HideType.RIGHT_HIDE:
                    return mouseInVerticalRange
                        && mouse.X >= -hiddenEdgeHitWidth
                        && mouse.X <= hiddenEdgeHitWidth;
                default:
                    return false;
            }
        }

        public static bool RestoreFromMarginHide(bool animate)
        {
            if (!IS_HIDE || window == null) return false;

            IS_HIDE = false;
            Interlocked.Increment(ref animationVersion);

            if (MainWindow.appData != null)
            {
                if (MainWindow.appData.AppConfig.AppAnimation)
                {
                    MainWindow.appData.AppConfig.IsShow = true;
                }
                else
                {
                    MainWindow.appData.AppConfig.IsShow = null;
                    if (window.Opacity < 1)
                    {
                        window.Opacity = 1;
                    }
                }
            }
            else if (window.Opacity < 1)
            {
                window.Opacity = 1;
            }

            if (!animate)
            {
                window.Left = expandedLeft;
                window.Top = expandedTop;
                window.Show();
                window.Visibility = Visibility.Visible;
                return true;
            }

            MainWindow.SuppressLostFocusHide();
            RunTimeStatus.MARGIN_HIDE_AND_OTHER_SHOW = true;
            WaitHide(500);
            window.Show();
            window.Visibility = Visibility.Visible;
            WindowUtil.BringToFront(window);

            switch (hiddenType)
            {
                case HideType.TOP_HIDE:
                    HideAnimation(window.Top, expandedTop, Window.TopProperty, HideType.TOP_SHOW);
                    break;
                case HideType.LEFT_HIDE:
                    HideAnimation(window.Left, expandedLeft, Window.LeftProperty, HideType.LEFT_SHOW);
                    break;
                case HideType.RIGHT_HIDE:
                    HideAnimation(window.Left, expandedLeft, Window.LeftProperty, HideType.RIGHT_SHOW);
                    break;
            }
            return true;
        }


        public static void StartHide()
        {
            ON_HIDE = true;
            if (timer != null) return;
            timer = new System.Windows.Forms.Timer
            {
                Interval = taskTime
            };//添加timer计时器，隐藏功能
            timer.Tick += HideWindow;
            timer.Start();
        }

        public static void StopHide()
        {
            ON_HIDE = false;
            if (timer == null) return;
            timer.Stop();
            timer.Dispose();
            timer = null;
            //功能关闭 如果界面是隐藏状态  那么要显示界面
            RestoreFromMarginHide(false);
        }


        private static void HideAnimation(double from, double to, DependencyProperty property, HideType hideType)
        {
            int version = Interlocked.Increment(ref animationVersion);
            Thread animationThread = new Thread(() =>
            {
                App.Current.Dispatcher.Invoke(() =>
                {
                    if (version != Volatile.Read(ref animationVersion)) return;

                    if (hideType <= HideType.RIGHT_SHOW)
                    {
                        animalTime = showTime;
                    }
                    else
                    {
                        animalTime = hideTime;
                    }

                    double step = (to - from) / animalTime;
                    bool moveVertical = hideType == HideType.TOP_HIDE || hideType == HideType.TOP_SHOW;
                    int count = 0;
                    while (count < animalTime)
                    {
                        if (version != Volatile.Read(ref animationVersion)) return;

                        if (moveVertical)
                        {
                            window.Top += step;
                        }
                        else
                        {
                            window.Left += step;
                        }
                        count++;
                        Thread.Sleep(1);
                    }

                    if (moveVertical)
                    {
                        window.Top = to;
                    }
                    else
                    {
                        window.Left = to;
                    }
                    if (hideType > HideType.RIGHT_SHOW)
                    {
                        window.Visibility = Visibility.Collapsed;
                    }
                });
            });
            animationThread.IsBackground = true;
            animationThread.Start();
            
            
        }

        private static void FadeAnimation(double from, double to)
        {
            new Thread(() =>
            {
                App.Current.Dispatcher.Invoke(() =>
                {
                    double time;
                    if (to == 0D)
                    {
                        time = fadeHideTime;
                    }
                    else
                    {
                        time = fadeShowTime;
                    }
                    DoubleAnimation opacityAnimation = new DoubleAnimation
                    {
                        From = from,
                        To = to,
                        Duration = new Duration(TimeSpan.FromMilliseconds(time))
                    };
                    opacityAnimation.Completed += (s, e) =>
                    {
                        //window.Opacity = to;
                        window.BeginAnimation(Window.OpacityProperty, null);
                    };
                    Timeline.SetDesiredFrameRate(opacityAnimation, 60);
                    window.BeginAnimation(Window.OpacityProperty, opacityAnimation);
                });
            }).Start();
        }


        public static void WaitHide(int waitTime)
        {
            int version = Interlocked.Increment(ref waitHideVersion);
            System.Threading.Thread t = new System.Threading.Thread(() =>
            {
                System.Threading.Thread.Sleep(waitTime);
                if (version == Volatile.Read(ref waitHideVersion))
                {
                    //修改状态为false 继续执行贴边隐藏
                    RunTimeStatus.MARGIN_HIDE_AND_OTHER_SHOW = false;
                }
            });
            t.IsBackground = true;
            t.Start();
        }





    }
}

