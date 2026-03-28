/// Entry point do pipeline ETL.
/// Orquestra as etapas Extract → Transform → Load e aceita argumentos de linha de comando.
module Program

open Types
open Extract
open Transform
open Load

/// Converte uma string de argumento CLI para um Status option.
/// <param name="s">Valor do argumento (ex: "Complete", "Pending", "Cancelled").</param>
/// <returns>Some Status se reconhecido; None caso contrário.</returns>
let private parseStatusArg (s: string) : Status option =
    match s.ToLower() with
    | "complete"  -> Some Complete
    | "pending"   -> Some Pending
    | "cancelled" -> Some Cancelled
    | _           -> None

/// Converte uma string de argumento CLI para um Origin option.
/// Aceita "O" ou "online" para Online; "P" ou "physical" para Physical.
/// <param name="s">Valor do argumento (ex: "O", "online", "P").</param>
/// <returns>Some Origin se reconhecido; None caso contrário.</returns>
let private parseOriginArg (s: string) : Origin option =
    match s.ToUpper() with
    | "O" | "ONLINE"   -> Some Online
    | "P" | "PHYSICAL" -> Some Physical
    | _                -> None

/// Analisa recursivamente os argumentos de linha de comando e extrai os filtros.
/// Suporta --status <valor> e --origin <valor>.
/// <param name="args">Lista de argumentos restantes a processar.</param>
/// <param name="statusOpt">Acumulador do filtro de status.</param>
/// <param name="originOpt">Acumulador do filtro de origem.</param>
/// <returns>Tupla (Status option, Origin option) com os filtros detectados.</returns>
let rec private parseArgs
    (args: string list)
    (statusOpt: Status option)
    (originOpt: Origin option) : Status option * Origin option =
    match args with
    | "--status" :: value :: rest -> parseArgs rest (parseStatusArg value) originOpt
    | "--origin" :: value :: rest -> parseArgs rest statusOpt (parseOriginArg value)
    | _ :: rest                   -> parseArgs rest statusOpt originOpt
    | []                          -> (statusOpt, originOpt)

/// Ponto de entrada principal. Executa o pipeline ETL completo:
/// 1. Parse dos argumentos CLI
/// 2. Extract: lê CSVs da pasta fonte/
/// 3. Transform: inner join, filtro, agregação por pedido e por mês
/// 4. Load: escreve os CSVs na pasta saida/
/// <param name="argv">Argumentos de linha de comando.</param>
/// <returns>Código de saída 0 (sucesso).</returns>
[<EntryPoint>]
let main (argv: string[]) =
    let args = argv |> Array.toList
    let (statusFilter, originFilter) = parseArgs args None None

    // --- Extract ---
    let orders = extractOrders     "fonte/order.csv"
    let items  = extractOrderItems "fonte/order_item.csv"

    // --- Transform ---
    let joined          = innerJoin orders items
    let filtered        = filterOrders statusFilter originFilter joined
    let summaries       = aggregateByOrder filtered
    let monthlyAverages = aggregateByMonth filtered

    // --- Load ---
    saveOrderSummaries  "saida/order_summary.csv"   summaries
    saveMonthlyAverages "saida/monthly_average.csv" monthlyAverages

    // --- Console report ---
    let statusStr = statusFilter |> Option.map string |> Option.defaultValue "todos"
    let originStr = originFilter |> Option.map string |> Option.defaultValue "todos"
    printfn "=== ETL Pipeline concluído ==="
    printfn "  Filtro status          : %s" statusStr
    printfn "  Filtro origin          : %s" originStr
    printfn "  Pedidos na saída       : %d" (List.length summaries)
    printfn "  Períodos mensais gerados: %d" (List.length monthlyAverages)
    printfn "  Saída principal  -> saida/order_summary.csv"
    printfn "  Saída adicional  -> saida/monthly_average.csv"

    0
