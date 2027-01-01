using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows;
using System.Diagnostics;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.ComponentModel;
using OkeOke.ZMPlayer;

namespace OkeOke.Net
{
    /// <summary>
   /// Displays a WinForms zmplayer control over a given placement target element in a WPF Window.
    /// Applies the opacity of the Window to the zmplayer.
    /// </summary>
    class MPlayerOverlayWF
    {
        Window _owner;
        FrameworkElement _placementTarget;
        //Form _form; // the top-level window holding the WebBrowser control
        WinFormMPlayer _mplayer;

        public WinFormMPlayer MPlayer 
        {
           get { return _mplayer; }
           set { _mplayer = value; }
        }

        public MPlayerOverlayWF(WinFormMPlayer mplayer, FrameworkElement placementTarget)
        {
           _mplayer = mplayer;

            _placementTarget = placementTarget;
            Window owner = Window.GetWindow(placementTarget);
            Debug.Assert(owner != null);
            _owner = owner;

            //_form = new Form();
            //_form.Opacity = owner.Opacity;
            //_form.ShowInTaskbar = false;
            //_form.FormBorderStyle = FormBorderStyle.None;
            //_mplayer.Dock = DockStyle.Fill;
            //_form.Controls.Add(_mplayer);

            owner.SizeChanged += delegate { OnSizeLocationChanged(); };
            owner.LocationChanged += delegate { OnSizeLocationChanged(); };
            _placementTarget.SizeChanged  += delegate { OnSizeLocationChanged(); };

            if (owner.IsVisible)
                InitialShow();
            else
                owner.SourceInitialized += delegate
                {
                     InitialShow();
                };

            DependencyPropertyDescriptor dpd = DependencyPropertyDescriptor.FromProperty(UIElement.OpacityProperty, typeof(Window));
            dpd.AddValueChanged(owner, delegate { _mplayer.Opacity = _owner.Opacity; });

            //_mplayer.FormClosing += delegate { try { _owner.Close(); } catch { } };
        }

        void InitialShow()
        {
           if (_mplayer == null)
              return;

            NativeWindow owner = new NativeWindow();
            owner.AssignHandle(((HwndSource)HwndSource.FromVisual(_owner)).Handle);
            _mplayer.Show(owner);
            owner.ReleaseHandle();

            _owner.Dispatcher.BeginInvoke(new Action(() => { Reposition(); }), DispatcherPriority.Input);
        }

        DispatcherOperation _repositionCallback;

        void OnSizeLocationChanged()
        {
            // To reduce flicker when transparency is applied without DWM composition, 
            // do resizing at lower priority.
            if (_repositionCallback == null)
                _repositionCallback = _owner.Dispatcher.BeginInvoke(new Action(()=>{ Reposition();}), DispatcherPriority.Input);
        }

        void Reposition()
        {
           if (_mplayer == null)
              return;

            _repositionCallback = null;

            Point offset = _placementTarget.TranslatePoint(new Point(), _owner);
            Point size = new Point(_placementTarget.ActualWidth, _placementTarget.ActualHeight);
            HwndSource hwndSource = (HwndSource)HwndSource.FromVisual(_owner);
            CompositionTarget ct = hwndSource.CompositionTarget;
            offset = ct.TransformToDevice.Transform(offset);
            size = ct.TransformToDevice.Transform(size);

            Win32.POINT screenLocation = new Win32.POINT(offset);
            Win32.ClientToScreen(hwndSource.Handle, ref screenLocation);
            Win32.POINT screenSize = new Win32.POINT(size);

            Win32.MoveWindow(_mplayer.Handle, screenLocation.X, screenLocation.Y, screenSize.X, screenSize.Y, true);
            _mplayer.SetBounds(screenLocation.X, screenLocation.Y, screenSize.X, screenSize.Y);
            _mplayer.Update();
            _mplayer.ResizeVideo();

            //_form.SetBounds(screenLocation.X, screenLocation.Y, screenSize.X, screenSize.Y);
            //_form.Update();
        }
    };
}
