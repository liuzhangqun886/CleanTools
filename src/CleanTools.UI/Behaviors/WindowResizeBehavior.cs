using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Xaml.Behaviors;

namespace CleanTools.UI.Behaviors
{
    /// <summary>
    /// 窗口调整大小行为 - 为无边框窗口提供边缘拖动调整大小功能
    /// </summary>
    public class WindowResizeBehavior : Behavior<Window>
    {
        #region 常量

        /// <summary>
        /// 调整大小边框厚度（像素）
        /// </summary>
        public const int ResizeBorderThickness = 8;

        /// <summary>
        /// 最小窗口宽度（像素）
        /// </summary>
        public const int MinWindowWidth = 800;

        /// <summary>
        /// 最小窗口高度（像素）
        /// </summary>
        public const int MinWindowHeight = 600;

        #endregion

        #region 字段

        private Window? _window;
        private HwndSource? _hwndSource;

        #endregion

        #region 生命周期方法

        /// <summary>
        /// 附加到窗口时调用
        /// </summary>
        protected override void OnAttached()
        {
            base.OnAttached();
            _window = AssociatedObject;

            if (_window != null)
            {
                _window.SourceInitialized += OnSourceInitialized;
                _window.MouseMove += OnMouseMove;
            }
        }

        /// <summary>
        /// 从窗口分离时调用
        /// </summary>
        protected override void OnDetaching()
        {
            base.OnDetaching();

            if (_window != null)
            {
                _window.SourceInitialized -= OnSourceInitialized;
                _window.MouseMove -= OnMouseMove;
            }

            if (_hwndSource != null)
            {
                _hwndSource.RemoveHook(WndProc);
                _hwndSource = null;
            }

            _window = null;
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 窗口源初始化完成
        /// </summary>
        private void OnSourceInitialized(object? sender, EventArgs e)
        {
            if (_window != null)
            {
                _hwndSource = PresentationSource.FromVisual(_window) as HwndSource;
                _hwndSource?.AddHook(WndProc);
            }
        }

        /// <summary>
        /// 鼠标移动事件 - 检测边缘并更改光标
        /// </summary>
        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_window == null)
                return;

            if (_window.WindowState == WindowState.Maximized)
            {
                _window.Cursor = Cursors.Arrow;
                return;
            }

            var position = e.GetPosition(_window);
            var direction = GetResizeDirection(position);

            _window.Cursor = direction switch
            {
                ResizeDirection.Left or ResizeDirection.Right => Cursors.SizeWE,
                ResizeDirection.Top or ResizeDirection.Bottom => Cursors.SizeNS,
                ResizeDirection.TopLeft or ResizeDirection.BottomRight => Cursors.SizeNWSE,
                ResizeDirection.TopRight or ResizeDirection.BottomLeft => Cursors.SizeNESW,
                _ => Cursors.Arrow
            };
        }

        /// <summary>
        /// 窗口消息处理
        /// </summary>
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_NCHITTEST = 0x0084;

            if (msg == WM_NCHITTEST && _window != null && _window.WindowState != WindowState.Maximized)
            {
                handled = true;

                // 获取鼠标位置
                var screenPoint = new Point(
                    (short)(lParam.ToInt32() & 0xFFFF),
                    (short)(lParam.ToInt32() >> 16));

                var clientPoint = _window.PointFromScreen(screenPoint);
                var direction = GetResizeDirection(clientPoint);

                // 返回对应的命中测试结果
                return direction switch
                {
                    ResizeDirection.Left => new IntPtr(10),      // HTLEFT
                    ResizeDirection.Right => new IntPtr(11),     // HTRIGHT
                    ResizeDirection.Top => new IntPtr(12),       // HTTOP
                    ResizeDirection.Bottom => new IntPtr(15),    // HTBOTTOM
                    ResizeDirection.TopLeft => new IntPtr(13),   // HTTOPLEFT
                    ResizeDirection.TopRight => new IntPtr(14),  // HTTOPRIGHT
                    ResizeDirection.BottomLeft => new IntPtr(16),// HTBOTTOMLEFT
                    ResizeDirection.BottomRight => new IntPtr(17),// HTBOTTOMRIGHT
                    _ => new IntPtr(1) // HTCLIENT
                };
            }

            return IntPtr.Zero;
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 根据鼠标位置判断调整方向
        /// </summary>
        private ResizeDirection GetResizeDirection(Point position)
        {
            if (_window == null)
                return ResizeDirection.None;

            var isLeft = position.X <= ResizeBorderThickness;
            var isRight = position.X >= _window.ActualWidth - ResizeBorderThickness;
            var isTop = position.Y <= ResizeBorderThickness;
            var isBottom = position.Y >= _window.ActualHeight - ResizeBorderThickness;

            // 角落优先
            if (isLeft && isTop) return ResizeDirection.TopLeft;
            if (isRight && isTop) return ResizeDirection.TopRight;
            if (isLeft && isBottom) return ResizeDirection.BottomLeft;
            if (isRight && isBottom) return ResizeDirection.BottomRight;

            // 边缘
            if (isLeft) return ResizeDirection.Left;
            if (isRight) return ResizeDirection.Right;
            if (isTop) return ResizeDirection.Top;
            if (isBottom) return ResizeDirection.Bottom;

            return ResizeDirection.None;
        }

        #endregion
    }

    /// <summary>
    /// 调整大小方向枚举
    /// </summary>
    public enum ResizeDirection
    {
        /// <summary>
        /// 无调整
        /// </summary>
        None,

        /// <summary>
        /// 左边缘
        /// </summary>
        Left,

        /// <summary>
        /// 右边缘
        /// </summary>
        Right,

        /// <summary>
        /// 上边缘
        /// </summary>
        Top,

        /// <summary>
        /// 下边缘
        /// </summary>
        Bottom,

        /// <summary>
        /// 左上角
        /// </summary>
        TopLeft,

        /// <summary>
        /// 右上角
        /// </summary>
        TopRight,

        /// <summary>
        /// 左下角
        /// </summary>
        BottomLeft,

        /// <summary>
        /// 右下角
        /// </summary>
        BottomRight
    }
}
