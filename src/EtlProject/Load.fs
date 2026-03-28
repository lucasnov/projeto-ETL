/// Módulo de carga de dados (impuro).
/// Contém funções que serializam Records para CSV e escrevem em disco.
/// As funções deste módulo produzem side effects (I/O de disco).
module Load

open Types

/// Escreve uma lista de linhas em um arquivo CSV, criando o diretório se necessário.
/// <param name="path">Caminho de destino do arquivo CSV.</param>
/// <param name="lines">Lista de strings a escrever (incluindo cabeçalho como primeiro elemento).</param>
let writeCsv (path: string) (lines: string list) : unit =
    let dir = System.IO.Path.GetDirectoryName(path)
    if dir <> "" && not (System.IO.Directory.Exists(dir)) then
        System.IO.Directory.CreateDirectory(dir) |> ignore
    System.IO.File.WriteAllLines(path, lines)

/// Serializa uma lista de OrderSummary e salva em CSV com colunas order_id,total_amount,total_taxes.
/// Valores numéricos são formatados com 2 casas decimais.
/// <param name="path">Caminho de destino do arquivo CSV.</param>
/// <param name="summaries">Lista de resumos de pedidos a salvar.</param>
let saveOrderSummaries (path: string) (summaries: OrderSummary list) : unit =
    let header = "order_id,total_amount,total_taxes"
    let rows =
        summaries
        |> List.map (fun s ->
            sprintf "%d,%.2f,%.2f" s.OrderId s.TotalAmount s.TotalTaxes)
    writeCsv path (header :: rows)

/// Serializa uma lista de MonthlyAverage e salva em CSV com colunas year,month,avg_amount,avg_taxes.
/// Valores numéricos são formatados com 2 casas decimais.
/// <param name="path">Caminho de destino do arquivo CSV.</param>
/// <param name="averages">Lista de médias mensais a salvar.</param>
let saveMonthlyAverages (path: string) (averages: MonthlyAverage list) : unit =
    let header = "year,month,avg_amount,avg_taxes"
    let rows =
        averages
        |> List.map (fun a ->
            sprintf "%d,%d,%.2f,%.2f" a.Year a.Month a.AvgAmount a.AvgTaxes)
    writeCsv path (header :: rows)
