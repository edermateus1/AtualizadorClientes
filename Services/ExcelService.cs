using ClosedXML.Excel;
using System.Collections.Generic;
using System.IO;

public class ClienteInfo
{
    public string BaseUrl { get; set; } = "";
    public string Nome { get; set; } = "";
    public string Versao { get; set; } = "";
}

public class ExcelService
{
    public List<ClienteInfo> LerClientes(string caminhoExcel)
    {
        var lista = new List<ClienteInfo>();

        using var workbook = new XLWorkbook(caminhoExcel);
        var worksheet = workbook.Worksheet(1);

        foreach (var row in worksheet.RowsUsed().Skip(1)) // Pula o cabeçalho
        {
            var baseUrl = row.Cell(1).GetValue<string>().Trim();
            var nome = row.Cell(2).GetValue<string>().Trim();
            var versao = row.Cell(3).GetValue<string>().Trim();

            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                lista.Add(new ClienteInfo
                {
                    BaseUrl = baseUrl,
                    Nome = nome,
                    Versao = versao
                });
            }
        }

        return lista;
    }
}
