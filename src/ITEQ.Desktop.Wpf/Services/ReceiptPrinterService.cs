using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ITEQ.Desktop.Wpf.Services
{
    public class ReceiptPrinterService
    {
        public void PrintReceipt80mm(FrameworkElement receiptVisual)
        {
            PrintDialog printDialog = new PrintDialog();
            printDialog.PrintQueue = GetThermalPrinterQueue();
            printDialog.PrintTicket.PageMediaSize = new PageMediaSize(80, 297); // 80mm x A4 height
            printDialog.PrintTicket.PageOrientation = System.Printing.PageOrientation.Portrait;
            printDialog.PrintVisual(receiptVisual, "POS Receipt 80mm");
        }

        private PrintQueue? GetThermalPrinterQueue()
        {
            // Optionally: select by printer name or default
            LocalPrintServer printServer = new LocalPrintServer();
            foreach (var queue in printServer.GetPrintQueues())
            {
                if (queue.Name.ToLower().Contains("80mm") || queue.Name.ToLower().Contains("thermal"))
                    return queue;
            }
            return printServer.DefaultPrintQueue;
        }
    }
}
