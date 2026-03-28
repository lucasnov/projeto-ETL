/// Módulo de transformação de dados (puro).
/// Todas as funções deste módulo são puras: sem side effects, sem estado mutável.
/// Utiliza explicitamente List.map, List.filter e List.fold para os cálculos.
module Transform

open Types

/// Realiza o inner join entre listas de Order e OrderItem pelo campo id/order_id.
/// Para cada pedido, filtra os itens cujo order_id corresponde ao id do pedido
/// e produz um JoinedOrderItem com os campos de ambas as tabelas.
/// <param name="orders">Lista de pedidos extraídos.</param>
/// <param name="items">Lista de itens de pedido extraídos.</param>
/// <returns>Lista de JoinedOrderItem resultante do inner join.</returns>
let innerJoin (orders: Order list) (items: OrderItem list) : JoinedOrderItem list =
    orders
    |> List.collect (fun order ->
        items
        |> List.filter (fun item -> item.OrderId = order.Id)
        |> List.map (fun item ->
            { OrderId   = order.Id
              ClientId  = order.ClientId
              OrderDate = order.OrderDate
              Status    = order.Status
              Origin    = order.Origin
              ProductId = item.ProductId
              Quantity  = item.Quantity
              Price     = item.Price
              Tax       = item.Tax }))

/// Filtra a lista de itens joined por status e/ou origem.
/// Parâmetros None significam "sem filtro" para aquela dimensão.
/// <param name="statusOpt">Filtro opcional de status (Pending, Complete ou Cancelled).</param>
/// <param name="originOpt">Filtro opcional de origem (Physical ou Online).</param>
/// <param name="items">Lista de JoinedOrderItem a filtrar.</param>
/// <returns>Lista filtrada de JoinedOrderItem.</returns>
let filterOrders
    (statusOpt: Status option)
    (originOpt: Origin option)
    (items: JoinedOrderItem list) : JoinedOrderItem list =
    items
    |> List.filter (fun item ->
        let statusMatch =
            match statusOpt with
            | Some s -> item.Status = s
            | None   -> true
        let originMatch =
            match originOpt with
            | Some o -> item.Origin = o
            | None   -> true
        statusMatch && originMatch)

/// Calcula a receita de um item: price * quantity.
/// <param name="item">Item joined com preço e quantidade.</param>
/// <returns>Receita do item (float).</returns>
let calculateRevenue (item: JoinedOrderItem) : float =
    item.Price * float item.Quantity

/// Calcula o imposto de um item: price * quantity * tax.
/// <param name="item">Item joined com preço, quantidade e alíquota.</param>
/// <returns>Valor do imposto do item (float).</returns>
let calculateTax (item: JoinedOrderItem) : float =
    item.Price * float item.Quantity * item.Tax

/// Agrega os itens joined por pedido, calculando total_amount e total_taxes.
/// Usa List.groupBy para agrupar, List.map para transformar e List.fold para somar.
/// <param name="items">Lista de JoinedOrderItem (filtrada ou completa).</param>
/// <returns>Lista de OrderSummary, um por pedido.</returns>
let aggregateByOrder (items: JoinedOrderItem list) : OrderSummary list =
    items
    |> List.groupBy (fun item -> item.OrderId)
    |> List.map (fun (orderId, groupItems) ->
        let totalAmount =
            groupItems
            |> List.map calculateRevenue
            |> List.fold (+) 0.0
        let totalTaxes =
            groupItems
            |> List.map calculateTax
            |> List.fold (+) 0.0
        { OrderId     = orderId
          TotalAmount = totalAmount
          TotalTaxes  = totalTaxes })

/// Agrega os itens por mês e ano, calculando a média de receita e impostos por pedido.
/// Etapas: (1) agrega por (orderId, year, month) para obter totais por pedido;
/// (2) agrupa por (year, month) e calcula médias com List.fold.
/// <param name="items">Lista de JoinedOrderItem (filtrada ou completa).</param>
/// <returns>Lista de MonthlyAverage ordenada por (year, month).</returns>
let aggregateByMonth (items: JoinedOrderItem list) : MonthlyAverage list =
    // Passo 1: total por pedido, com chave (orderId, year, month)
    let orderTotals =
        items
        |> List.groupBy (fun item ->
            (item.OrderId, item.OrderDate.Year, item.OrderDate.Month))
        |> List.map (fun ((_, year, month), groupItems) ->
            let totalAmount =
                groupItems |> List.map calculateRevenue |> List.fold (+) 0.0
            let totalTaxes =
                groupItems |> List.map calculateTax |> List.fold (+) 0.0
            (year, month, totalAmount, totalTaxes))

    // Passo 2: média por (year, month)
    orderTotals
    |> List.groupBy (fun (year, month, _, _) -> (year, month))
    |> List.map (fun ((year, month), summaries) ->
        let count = float (List.length summaries)
        let sumAmount =
            summaries
            |> List.map (fun (_, _, amt, _) -> amt)
            |> List.fold (+) 0.0
        let sumTaxes =
            summaries
            |> List.map (fun (_, _, _, tax) -> tax)
            |> List.fold (+) 0.0
        { Year      = year
          Month     = month
          AvgAmount = sumAmount / count
          AvgTaxes  = sumTaxes  / count })
    |> List.sortBy (fun avg -> (avg.Year, avg.Month))
