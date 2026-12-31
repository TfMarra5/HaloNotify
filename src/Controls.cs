using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms = System.Windows.Forms;

partial class Halo
{
    sealed class TraySkin : Forms.ToolStripProfessionalRenderer
    {
        static readonly System.Drawing.Color Base = System.Drawing.Color.FromArgb(22, 24, 39);
        static readonly System.Drawing.Color Mint = System.Drawing.Color.FromArgb(112, 210, 255);
        public TraySkin()
        {
            RoundedEdges = false;
        }
        protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e) => e.Graphics.Clear(Base);
        protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e)
        {
        }
        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected)
                return;
            using var brush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(43, 54, 78));
            e.Graphics.FillRectangle(brush, 0, 0, e.Item.Width, e.Item.Height);
            using var stripe = new System.Drawing.SolidBrush(Mint);
            e.Graphics.FillRectangle(stripe, 0, 0, 3, e.Item.Height);
        }
        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected || e.Item is Forms.ToolStripLabel || e.Item is Forms.ToolStripMenuItem { Checked: true }
                ? Mint : System.Drawing.Color.WhiteSmoke;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Mint;
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e)
        {
            using var brush = new System.Drawing.SolidBrush(Mint);
            e.Graphics.FillEllipse(brush, e.ImageRectangle.Left + 4, e.ImageRectangle.Top + 4, 8, 8);
        }
        protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
        {
            using var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(53, 61, 83));
            e.Graphics.DrawLine(pen, 10, 3, e.Item.Width - 10, 3);
        }
        protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
        {
            using var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(62, 74, 96));
            e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
    }

    static void StyleChoice(ComboBox box)
    {
        box.Foreground = Brushes.White;
        box.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ComboBox'>
          <Grid>
            <ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}'>
              <ToggleButton.Template>
                <ControlTemplate TargetType='ToggleButton'>
                  <Border Background='#303852' CornerRadius='7'><Path Data='M0 0 L4 4 L8 0' Stroke='#7CD7FF' StrokeThickness='1.5' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0'/></Border>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' Margin='10,0,26,0' VerticalAlignment='Center' IsHitTestVisible='False'/>
            <Popup Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True'>
              <Border Background='#282F46' Width='160' CornerRadius='8' Padding='4' BorderBrush='#44516E' BorderThickness='1'>
                <ItemsPresenter/>
              </Border>
            </Popup>
          </Grid>
        </ControlTemplate>");
        var style = new Style(typeof(ComboBoxItem));
        style.Setters.Add(new Setter(ForegroundProperty, Brushes.White));
        style.Setters.Add(new Setter(TemplateProperty, System.Windows.Markup.XamlReader.Parse(@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ComboBoxItem'>
          <Border Name='Row' Background='Transparent' Padding='9,6' CornerRadius='5'><ContentPresenter/></Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsSelected' Value='True'><Setter Property='Foreground' Value='#74CCFF'/></Trigger>
            <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Row' Property='Background' Value='#414D69'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>")));
        box.ItemContainerStyle = style;
    }

    static double MeasureLine(string value, int font, bool bold)
    {
        var line = new TextBlock { Text = value, FontSize = font, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };
        line.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return line.DesiredSize.Width;
    }


    static void StyleAction(Button button, bool primary = false)
    {
        button.Background = Ink(primary ? "#74CCFF" : "#292E44");
        button.Foreground = Ink(primary ? "#101725" : "#EDF2FF");
        button.FontWeight = FontWeights.SemiBold;
        button.Cursor = System.Windows.Input.Cursors.Hand;
        button.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
        <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
          <Border Name='Frame' Background='{TemplateBinding Background}' CornerRadius='10'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Frame' Property='Opacity' Value='0.82'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='Frame' Property='Opacity' Value='0.65'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Frame' Property='Opacity' Value='0.5'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>");
    }
}
