using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

/// <summary>讓清單／下拉選單在項目文字過長時仍可完整檢視（水平捲軸或加寬下拉清單）。</summary>
internal static class ListFit
{
    /// <summary>啟用水平捲軸並依最長項目設定捲動範圍。</summary>
    public static void FitHorizontal(ListBox lb)
    {
        lb.HorizontalScrollbar = true;
        int max = 0;
        foreach (var it in lb.Items)
        {
            int w = TextRenderer.MeasureText(lb.GetItemText(it), lb.Font, new Size(int.MaxValue, 0), TextFormatFlags.NoPadding).Width;
            if (w > max) max = w;
        }
        lb.HorizontalExtent = max + 12;
    }

    /// <summary>下拉清單寬度至少容納最長項目（不小於控制項寬度）。</summary>
    public static void FitDropDown(ComboBox cb)
    {
        int max = cb.Width;
        foreach (var it in cb.Items)
        {
            int w = TextRenderer.MeasureText(cb.GetItemText(it), cb.Font, new Size(int.MaxValue, 0), TextFormatFlags.NoPadding).Width
                    + SystemInformation.VerticalScrollBarWidth + 8;
            if (w > max) max = w;
        }
        cb.DropDownWidth = max;
    }
}
