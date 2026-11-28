using System.Runtime.InteropServices;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();
app.UseCors();

app.MapPost("/imprimir", async (ImprimirRequest req) =>
{
    try
    {
        var nomePrinter = "HPRT MPT-II";
        await Task.Run(() =>
        {
            foreach (var ticket in req.Tickets)
            {
                var buffer = BuildTicket(ticket);
                SendRaw(nomePrinter, buffer);
                Thread.Sleep(300);
            }
        });
        return Results.Ok(new { sucesso = true });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { erro = ex.Message });
    }
});

app.Run("http://localhost:5100");

static byte[] BuildTicket(TicketDto t)
{
    var bytes = new List<byte>();
    void Push(params byte[][] cmds) => Array.ForEach(cmds, c => bytes.AddRange(c));
    void Text(string s) => bytes.AddRange(Encoding.ASCII.GetBytes(s));
    void Line(string s) { Text(s); Push([0x0A]); }
    void Empty() => Push([0x0A]);
    void Dash() => Line("- - - - - - - - - - - -");

    Push([0x1B, 0x40]);
    Push([0x1B, 0x61, 0x01]);
    Push([0x1B, 0x45, 0x01]);
    Line(t.EventoNome.Length > 32 ? t.EventoNome[..32] : t.EventoNome);
    Push([0x1B, 0x45, 0x00]);
    Dash();
    Empty();
    Push([0x1B, 0x61, 0x00]);
    Line($"Item: {t.NomeItem}");
    Empty();
    Push([0x1B, 0x61, 0x01]);
    Push([0x1B, 0x45, 0x01]);
    Push([0x1B, 0x21, 0x30]);
    Line(t.Codigo);
    Push([0x1B, 0x21, 0x00]);
    Push([0x1B, 0x45, 0x00]);
    Line(DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
    Empty();
    Dash();
    Push([0x1B, 0x45, 0x01]);
    Line("* KERMA EVENTOS *");
    Push([0x1B, 0x45, 0x00]);
    Line("By Dotlin Systems");
    Empty();
    Dash();
    Empty(); Empty();
    Push([0x1D, 0x56, 0x41, 0x10]);
    return [.. bytes];
}

static void SendRaw(string printer, byte[] data)
{
    if (!OpenPrinter(printer, out var h, IntPtr.Zero))
        throw new InvalidOperationException($"Impressora não encontrada: {printer}");
    var doc = new DOCINFO { pDocName = "Kerma", pDataType = "RAW" };
    StartDocPrinter(h, 1, ref doc);
    StartPagePrinter(h);
    var p = Marshal.AllocCoTaskMem(data.Length);
    Marshal.Copy(data, 0, p, data.Length);
    WritePrinter(h, p, data.Length, out _);
    Marshal.FreeCoTaskMem(p);
    EndPagePrinter(h);
    EndDocPrinter(h);
    ClosePrinter(h);
}

[DllImport("winspool.drv", CharSet = CharSet.Auto)] static extern bool OpenPrinter(string n, out IntPtr h, IntPtr d);
[DllImport("winspool.drv")] static extern bool ClosePrinter(IntPtr h);
[DllImport("winspool.drv", CharSet = CharSet.Auto)] static extern bool StartDocPrinter(IntPtr h, int l, [In] ref DOCINFO d);
[DllImport("winspool.drv")] static extern bool EndDocPrinter(IntPtr h);
[DllImport("winspool.drv")] static extern bool StartPagePrinter(IntPtr h);
[DllImport("winspool.drv")] static extern bool EndPagePrinter(IntPtr h);
[DllImport("winspool.drv")] static extern bool WritePrinter(IntPtr h, IntPtr b, int n, out int w);

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
struct DOCINFO
{
    [MarshalAs(UnmanagedType.LPTStr)] public string pDocName;
    [MarshalAs(UnmanagedType.LPTStr)] public string? pOutputFile;
    [MarshalAs(UnmanagedType.LPTStr)] public string pDataType;
}

record TicketDto(string Codigo, string NomeItem, string EventoNome);
record ImprimirRequest(List<TicketDto> Tickets);