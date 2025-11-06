using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Controls;

namespace TouhouLauncher
{
    public class DragAdorner : Adorner
    {
        private readonly UIElement _child;
        private double _left;
        private double _top;

        public DragAdorner(UIElement adornedElement, UIElement adornment)
            : base(adornedElement)
        {
            _child = adornment;

            IsHitTestVisible = false;

            AddVisualChild(_child);
        }

        public void SetPosition(double left, double top)
        {
            _left = left;
            _top = top;
            InvalidateVisual();
        }

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => _child;

        protected override Size MeasureOverride(Size constraint)
        {
            _child.Measure(constraint);
            return _child.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _child.Arrange(new Rect(finalSize));
            return finalSize;
        }

        public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
        {
            var result = new GeneralTransformGroup();
            result.Children.Add(base.GetDesiredTransform(transform));
            result.Children.Add(new TranslateTransform(_left, _top));
            return result;
        }
    }
}
