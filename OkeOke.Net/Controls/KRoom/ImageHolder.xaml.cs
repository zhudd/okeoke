using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
//using TransitionEffects;
using System.Windows.Media.Animation;
using OkeOke.Common.Data;
using OkeOke.Common;
using System.ComponentModel;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for ImageHolder.xaml
   /// </summary>
   public partial class ImageHolder : UserControl
   {
      //#region TransitionEffects
      //private static TransitionEffect[][] transitionEffects = new TransitionEffect[][]
      //  {
      //      new TransitionEffect[]
      //      {
      //          new ShrinkTransitionEffect(),
      //          new BlindsTransitionEffect(),
      //          new CloudRevealTransitionEffect(),
      //          new RandomCircleRevealTransitionEffect(),
      //          new FadeTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new WaveTransitionEffect(),
      //          new RadialWiggleTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {  
      //          new BloodTransitionEffect(),
      //          new CircleStretchTransitionEffect(),
      //      },   
      //      new TransitionEffect[]
      //      {  
      //          new DisolveTransitionEffect(),
      //          new DropFadeTransitionEffect(),   
      //      },
      //      new TransitionEffect[]
      //      {
      //          new RotateCrumbleTransitionEffect(),
      //          new WaterTransitionEffect(),
      //          new CrumbleTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new RadialBlurTransitionEffect(),
      //          new CircularBlurTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new PixelateTransitionEffect(),
      //          new PixelateInTransitionEffect(),
      //          new PixelateOutTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {   
      //          new SwirlGridTransitionEffect(Math.PI * 4), 
      //          new SwirlGridTransitionEffect(Math.PI * 16),
      //          new SmoothSwirlGridTransitionEffect(Math.PI * 4),
      //          new SmoothSwirlGridTransitionEffect(Math.PI * 16),
      //          new SmoothSwirlGridTransitionEffect(-Math.PI * 8),
      //          new SmoothSwirlGridTransitionEffect(-Math.PI * 6),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new MostBrightTransitionEffect(),
      //          new LeastBrightTransitionEffect(),
      //          new SaturateTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new BandedSwirlTransitionEffect(Math.PI / 5.0, 50.0),
      //          new BandedSwirlTransitionEffect(Math.PI, 10.0),
      //          new BandedSwirlTransitionEffect(-Math.PI, 10.0),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new CircleRevealTransitionEffect { FuzzyAmount= 0.0} , 
      //          new CircleRevealTransitionEffect { FuzzyAmount= 0.1},
      //          new CircleRevealTransitionEffect { FuzzyAmount=0.5} 
      //      },
      //      new TransitionEffect[]
      //      {
      //          /* (Point origin, Point normal, Point offset, double fuzziness)*/ 
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-0.2, -0.2), LineNormal = new Point(1, 0), LineOffset= new Point(1.4, 0), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(1.2, -0.2), LineNormal = new Point(-1, 0), LineOffset= new Point(-1.4, 0), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-.2, -0.2), LineNormal = new Point(0, 1), LineOffset= new Point(0, 1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-0.2, 1.2), LineNormal = new Point(0, -1), LineOffset= new Point(0, -1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-0.2, -0.2), LineNormal = new Point(1, 1), LineOffset= new Point(1.4, 1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(1.2, 1.2), LineNormal = new Point(-1, -1), LineOffset= new Point(-1.4, -1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(1.2, -0.2), LineNormal = new Point(-1, 1), LineOffset= new Point(-1.4, 1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-0.2, 1.2), LineNormal = new Point(1, -1), LineOffset= new Point(1.4, -1.4), FuzzyAmount = 0.2},
      //      },
      //      new TransitionEffect[]
      //      {
      //          new RippleTransitionEffect(),
      //          new RippleTransitionEffect(),
      //          new RippleTransitionEffect(),
      //          new RippleTransitionEffect(),
      //          new RippleTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new SlideInTransitionEffect{ SlideAmount= new Point(1, 0)},
      //          new SlideInTransitionEffect{ SlideAmount=new Point(0, 1)},
      //          new SlideInTransitionEffect{ SlideAmount=new Point(-1, 0)},
      //          new SlideInTransitionEffect{ SlideAmount=new Point(0, -1)},
      //      },
      //      new TransitionEffect[]
      //      {
      //          new SwirlTransitionEffect(Math.PI * 4),
      //          new SwirlTransitionEffect(-Math.PI * 4),
      //          new SwirlTransitionEffect(Math.PI * 4),
      //          new SwirlTransitionEffect(-Math.PI * 4),
      //      },
      //  };

      //private static TransitionEffect[][] transitionEffectsSingle = new TransitionEffect[][]
      //  {
      //      new TransitionEffect[]
      //      {
      //          new ShrinkTransitionEffect(), 
      //      }, 
      //      new TransitionEffect[]
      //      { 
      //          new BlindsTransitionEffect(),
      //      }, 
      //      new TransitionEffect[]
      //      { 
      //          new CloudRevealTransitionEffect(),
      //      }, 
      //      new TransitionEffect [] 
      //      { 
      //          new RandomCircleRevealTransitionEffect(),
      //      }, 
      //      new  TransitionEffect [] 
      //      { 
      //          new FadeTransitionEffect(),
      //      }, 
      //      new TransitionEffect[]
      //      {
      //          new WaveTransitionEffect(),
      //      },   
      //      new TransitionEffect[]
      //      { 
      //          new RadialWiggleTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {  
      //          new BloodTransitionEffect(),
      //      },  
      //      new TransitionEffect[]
      //      { 
      //          new CircleStretchTransitionEffect(),
      //      },   
      //      new TransitionEffect[]
      //      {  
      //          new DisolveTransitionEffect(),
      //      },   
      //      new TransitionEffect[]
      //      {
      //          new DropFadeTransitionEffect(),   
      //      },
      //      new TransitionEffect[]
      //      {
      //          new RotateCrumbleTransitionEffect(),
      //      },   
      //      new TransitionEffect[]
      //      { 
      //          new WaterTransitionEffect(),
      //      },   
      //      new TransitionEffect[]
      //      { 
      //          new CrumbleTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new RadialBlurTransitionEffect(),
      //      },   
      //      new TransitionEffect[]
      //      { 
      //          new CircularBlurTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new PixelateTransitionEffect(),
      //          new PixelateInTransitionEffect(),
      //          new PixelateOutTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {   
      //          new SwirlGridTransitionEffect(Math.PI * 4), 
      //          new SwirlGridTransitionEffect(Math.PI * 16),
      //          new SmoothSwirlGridTransitionEffect(Math.PI * 4),
      //          new SmoothSwirlGridTransitionEffect(Math.PI * 16),
      //          new SmoothSwirlGridTransitionEffect(-Math.PI * 8),
      //          new SmoothSwirlGridTransitionEffect(-Math.PI * 6),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new MostBrightTransitionEffect(),
      //          new LeastBrightTransitionEffect(),
      //      },   
      //      new TransitionEffect[]
      //      { 
      //          new SaturateTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new BandedSwirlTransitionEffect(Math.PI / 5.0, 50.0),
      //          new BandedSwirlTransitionEffect(Math.PI, 10.0),
      //          new BandedSwirlTransitionEffect(-Math.PI, 10.0),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new CircleRevealTransitionEffect { FuzzyAmount= 0.0} , 
      //          new CircleRevealTransitionEffect { FuzzyAmount= 0.1},
      //          new CircleRevealTransitionEffect { FuzzyAmount=0.5} 
      //      },
      //      new TransitionEffect[]
      //      {
      //          /* (Point origin, Point normal, Point offset, double fuzziness)*/ 
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-0.2, -0.2), LineNormal = new Point(1, 0), LineOffset= new Point(1.4, 0), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(1.2, -0.2), LineNormal = new Point(-1, 0), LineOffset= new Point(-1.4, 0), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-.2, -0.2), LineNormal = new Point(0, 1), LineOffset= new Point(0, 1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-0.2, 1.2), LineNormal = new Point(0, -1), LineOffset= new Point(0, -1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-0.2, -0.2), LineNormal = new Point(1, 1), LineOffset= new Point(1.4, 1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(1.2, 1.2), LineNormal = new Point(-1, -1), LineOffset= new Point(-1.4, -1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(1.2, -0.2), LineNormal = new Point(-1, 1), LineOffset= new Point(-1.4, 1.4), FuzzyAmount = 0.2},
      //          new LineRevealTransitionEffect{LineOrigin= new Point(-0.2, 1.2), LineNormal = new Point(1, -1), LineOffset= new Point(1.4, -1.4), FuzzyAmount = 0.2},
      //      },
      //      new TransitionEffect[]
      //      {
      //          new RippleTransitionEffect(),
      //          new RippleTransitionEffect(),
      //          new RippleTransitionEffect(),
      //          new RippleTransitionEffect(),
      //          new RippleTransitionEffect(),
      //      },
      //      new TransitionEffect[]
      //      {
      //          new SlideInTransitionEffect{ SlideAmount= new Point(1, 0)},
      //          new SlideInTransitionEffect{ SlideAmount=new Point(0, 1)},
      //          new SlideInTransitionEffect{ SlideAmount=new Point(-1, 0)},
      //          new SlideInTransitionEffect{ SlideAmount=new Point(0, -1)},
      //      },
      //      new TransitionEffect[]
      //      {
      //          new SwirlTransitionEffect(Math.PI * 4),
      //          new SwirlTransitionEffect(-Math.PI * 4),
      //          new SwirlTransitionEffect(Math.PI * 4),
      //          new SwirlTransitionEffect(-Math.PI * 4),
      //      },
      //  };
      //#endregion

      public int InnerBorderThickness
      {
         get { return (int)GetValue(InnerBorderThicknessProperty); }
         set { SetValue(InnerBorderThicknessProperty, value); }
      }
      public static readonly DependencyProperty InnerBorderThicknessProperty =
          DependencyProperty.Register("InnerBorderThickness", typeof(int), typeof(ImageHolder), new FrameworkPropertyMetadata(0));

      private static Random _rand = new Random();

      private static string UnknownSingerPhoto = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "photos"), "unknown.png"));
      private static string UnknownMaleSingerPhoto = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"photos"), "unknown_male.png"));
      private static string UnknownFemaleSingerPhoto = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"photos"), "unknown_Female.png"));
      private static string UnknownGroupSingerPhoto = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"photos"), "unknown_group.png"));

      private static bool _useOrder = true;
      private static int _nextEffect = 0;
      private static int _usedTimes = 0;

      //private static TransitionEffect _effect = null;

      private PhotoSlideShow PhotoSlideShow = new PhotoSlideShow();

      private BitmapImage _currentImage;
      private BitmapImage _nextImage;

      private bool _changePhotoPending = false;

      private ImageHolderData HolderData { get; set; }

      static ImageHolder()
      {
         //SetNextEffect();

         if (!System.IO.File.Exists(UnknownMaleSingerPhoto))
            UnknownMaleSingerPhoto = UnknownSingerPhoto;
         if (!System.IO.File.Exists(UnknownFemaleSingerPhoto))
            UnknownFemaleSingerPhoto = UnknownSingerPhoto;
         if (!System.IO.File.Exists(UnknownGroupSingerPhoto))
            UnknownGroupSingerPhoto = UnknownSingerPhoto;
      }

      public ImageHolder()
      {
         InitializeComponent();

         this.Loaded += new RoutedEventHandler(ImageHolder_Loaded);

         this.DataContextChanged += new DependencyPropertyChangedEventHandler(ImageHolder_DataContextChanged);

         HolderData = new ImageHolderData();
         HolderData.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(data_PropertyChanged);
      }

      void ImageHolder_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         Singer singer = this.DataContext as Singer;
         if (singer != null)
         {
            this.Visibility = System.Windows.Visibility.Visible;
            HolderData.Name = singer.Name;
            bool imageNotFound = false;
            string imagePath = UnknownSingerPhoto;
            try
            {
               imagePath = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                  System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "photos"),
                  string.Format("{0}.jpg", string.IsNullOrEmpty(singer.Name) ? "unknown" : singer.Name)));
               if (!System.IO.File.Exists(imagePath))
               {
                  imagePath = imagePath.Replace(".jpg", ".bmp");
                  if (!System.IO.File.Exists(imagePath))
                  {
                     imagePath = imagePath.Replace(".jpg", ".bmp");
                     if (!System.IO.File.Exists(imagePath))
                     {
                        imageNotFound = true;
                     }
                  }
               }
            }
            catch
            {
               imageNotFound = true;
            }
            if (imageNotFound)
            {
               if (!singer.Type.HasValue)
               {
                  imagePath = UnknownSingerPhoto;
               }
               else
               {
                  switch (singer.Type)
                  {
                     case 1:
                        imagePath = UnknownMaleSingerPhoto;
                        break;
                     case 2:
                        imagePath = UnknownFemaleSingerPhoto;
                        break;
                     case 3:
                        imagePath = UnknownGroupSingerPhoto;
                        break;
                     default:
                        imagePath = UnknownSingerPhoto;
                        break;
                  }
               }
            }

            BitmapImage image = null;
            try
            {
               if (System.IO.File.Exists(imagePath))
                  image = new BitmapImage(new Uri(imagePath));
            }
            catch { }

            this._nextImage = image;
            
            bool isMyFav = false;
            Execute.OnUIThread(new Action(() =>
               {
                  isMyFav = StaticAccessor.OkeDBAccessor.IsMyFavorite(singer);
               }));
            HolderData.IsMyFavorite = isMyFav;

            //this will trigger loading image
            HolderData.ImageFile = imagePath;
         }
         else
         {
            this.Visibility = System.Windows.Visibility.Hidden;
         }
      }

      void data_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
      {
         if (e.PropertyName == "ImageFile")
         {
            SetNewImage();
         }
         else if (e.PropertyName == "IsHidden")
         {
            ChangeVisibility();
         }
      }

      void ImageHolder_Loaded(object sender, RoutedEventArgs e)
      {
         scaleTransform.CenterX = this.ActualWidth / 2;
         scaleTransform.CenterY = this.ActualHeight / 2;

         if (_changePhotoPending)
         {
            ChangePhoto(true);
         }
      }

      private void ChangePhoto(bool applyTransitionEffect)
      {
         if (this.PhotoSlideShow != null /*&& !this.oldChild.ImageDownloadInProgress*/ )
         {
            if (applyTransitionEffect)
            {
               this.SwapChildren();
               this.ApplyTransitionEffect();
            }
            else
            {
               this.currentChild.Source = _nextImage;
               this.oldChild.Source = _currentImage;

               _currentImage = _nextImage;               
            }

            if (HolderData.IsMyFavorite)
            {
               favImage.Visibility = System.Windows.Visibility.Visible;               
            }
            else
               favImage.Visibility = System.Windows.Visibility.Collapsed;
         }

         _changePhotoPending = false;
      }

      private void SwapChildren()
      {
         this.currentChild.Source = _nextImage;
         this.oldChild.Source = _currentImage;

         this.oldChild.Effect = null;
      }

      private void ApplyTransitionEffect()
      {
         if (!StaticAccessor.Configuration.EnableImageTransition)
            return;

         throw new NotImplementedException();

         //if (this.currentChild.Source == null)
         //   this.Visibility = System.Windows.Visibility.Hidden;
         //else if (this.Visibility != System.Windows.Visibility.Visible)
         //   this.Visibility = System.Windows.Visibility.Visible;

         ////TransitionEffect[] effectGroup = transitionEffects[this.rand.Next(transitionEffects.Length)];
         ////TransitionEffect effect = effectGroup[this.rand.Next(effectGroup.Length)];

         ////if (_useOrder)
         ////{
         ////   effectGroup = transitionEffectsSingle[_nextEffect % transitionEffectsSingle.Length];
         ////   effect = effectGroup[0];

         ////   if (++_usedTimes == 2)
         ////   {
         ////      _usedTimes = 0;
         ////      _nextEffect++;
         ////   }

         ////   if (_nextEffect == transitionEffectsSingle.Length)
         ////   {
         ////      _useOrder = false;
         ////   }
         ////}

         ////RandomizedTransitionEffect randEffect = effect as RandomizedTransitionEffect;
         ////if (randEffect != null)
         ////{
         ////   randEffect.RandomSeed = this.rand.NextDouble();
         ////}

         ////DoubleAnimation da = new DoubleAnimation(0.0, 1.0, new Duration(TimeSpan.FromSeconds(2.5)), FillBehavior.HoldEnd);
         ////da.AccelerationRatio = 0.3;
         ////da.DecelerationRatio = 0.3;

         //DoubleAnimationUsingKeyFrames da = new DoubleAnimationUsingKeyFrames();
         //da.Duration = new Duration(TimeSpan.FromSeconds(2.5));
         //da.FillBehavior = FillBehavior.HoldEnd;

         //LinearDoubleKeyFrame fram1 = new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0));
         //da.KeyFrames.Add(fram1);

         //LinearDoubleKeyFrame fram2 = new LinearDoubleKeyFrame(0.8, KeyTime.FromPercent(.70));
         //da.KeyFrames.Add(fram2);

         //SplineDoubleKeyFrame fram3 = new SplineDoubleKeyFrame(1, KeyTime.FromPercent(1));
         //fram3.KeySpline = new KeySpline(0.28, 0.4, 0.25, 0.88);
         //da.KeyFrames.Add(fram3);

         //da.Completed += new EventHandler(this.TransitionCompleted);
         //_effect.BeginAnimation(TransitionEffect.ProgressProperty, da);

         //VisualBrush vb = new VisualBrush(this.oldChild);
         //vb.Viewbox = new Rect(0, 0, this.oldChild.ActualWidth, this.oldChild.ActualHeight);
         //vb.ViewboxUnits = BrushMappingMode.Absolute;

         //_effect.OldImage = vb;
         //this.currentChild.Effect = _effect;
      }

      public static void SetNextEffect()
      {
         throw new NotImplementedException();

         //TransitionEffect[] effectGroup = transitionEffects[_rand.Next(transitionEffects.Length)];
         //_effect = effectGroup[_rand.Next(effectGroup.Length)];
         //if (_useOrder)
         //{
         //   effectGroup = transitionEffectsSingle[_nextEffect % transitionEffectsSingle.Length];
         //   _effect = effectGroup[0];

         //   if (++_usedTimes == 2)
         //   {
         //      _usedTimes = 0;
         //      _nextEffect++;
         //   }

         //   if (_nextEffect == transitionEffectsSingle.Length)
         //   {
         //      _useOrder = false;
         //   }
         //}
      }

      private void TransitionCompleted(object sender, EventArgs e)
      {
         this.currentChild.Effect = null;
         _currentImage = _nextImage;
      }

      private void SetNewImage()
      {
         if (this.IsLoaded)
            ChangePhoto(true);
         else
            _changePhotoPending = true;
      }

      private void ChangeVisibility()
      {
         bool isHidden = (this.DataContext as ImageHolderData).IsHidden;
         if (isHidden)
            this.Visibility = System.Windows.Visibility.Hidden;
         else
            this.Visibility = System.Windows.Visibility.Visible;
      }

      public void RefreshMyFavoriteSetting(bool isMyFav)
      {
         HolderData.IsMyFavorite = isMyFav;
         if (HolderData.IsMyFavorite)
         {
            favImage.Visibility = System.Windows.Visibility.Visible;
         }
         else
            favImage.Visibility = System.Windows.Visibility.Collapsed;
      }
   }
}
