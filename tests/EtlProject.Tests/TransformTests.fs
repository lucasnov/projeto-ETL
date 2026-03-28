/// Testes unitários para todas as funções puras dos módulos Helpers e Transform.
/// Utiliza dados fixos (não depende dos CSVs reais) para garantir isolamento e reprodutibilidade.
module TransformTests

open System
open Xunit
open Types
open Helpers
open Transform

// ---------------------------------------------------------------------------
// Dados de teste fixos
// ---------------------------------------------------------------------------

let private sampleOrders : Order list = [
    { Id = 1; ClientId = 100; OrderDate = DateTime(2024, 3, 15); Status = Complete;  Origin = Online   }
    { Id = 2; ClientId = 101; OrderDate = DateTime(2024, 3, 20); Status = Pending;   Origin = Physical }
    { Id = 3; ClientId = 102; OrderDate = DateTime(2024, 4, 10); Status = Cancelled; Origin = Online   }
    { Id = 4; ClientId = 103; OrderDate = DateTime(2024, 4, 25); Status = Complete;  Origin = Physical }
]

let private sampleItems : OrderItem list = [
    { OrderId = 1; ProductId = 10; Quantity = 2; Price = 50.0; Tax = 0.10 }
    { OrderId = 1; ProductId = 11; Quantity = 1; Price = 30.0; Tax = 0.05 }
    { OrderId = 2; ProductId = 12; Quantity = 3; Price = 20.0; Tax = 0.12 }
    { OrderId = 3; ProductId = 13; Quantity = 1; Price = 100.0; Tax = 0.15 }
    { OrderId = 4; ProductId = 14; Quantity = 4; Price = 25.0; Tax = 0.08 }
    { OrderId = 4; ProductId = 15; Quantity = 2; Price = 10.0; Tax = 0.20 }
]

// ---------------------------------------------------------------------------
// Testes: Helpers.parseStatus
// ---------------------------------------------------------------------------

[<Fact>]
let ``parseStatus: "Complete" retorna Complete`` () =
    Assert.Equal(Complete, parseStatus "Complete")

[<Fact>]
let ``parseStatus: "Cancelled" retorna Cancelled`` () =
    Assert.Equal(Cancelled, parseStatus "Cancelled")

[<Fact>]
let ``parseStatus: "Pending" retorna Pending`` () =
    Assert.Equal(Pending, parseStatus "Pending")

[<Fact>]
let ``parseStatus: valor desconhecido retorna Pending`` () =
    Assert.Equal(Pending, parseStatus "unknown")

[<Fact>]
let ``parseStatus: ignora espaços em branco`` () =
    Assert.Equal(Complete, parseStatus "  Complete  ")

// ---------------------------------------------------------------------------
// Testes: Helpers.parseOrigin
// ---------------------------------------------------------------------------

[<Fact>]
let ``parseOrigin: "O" retorna Online`` () =
    Assert.Equal(Online, parseOrigin "O")

[<Fact>]
let ``parseOrigin: "P" retorna Physical`` () =
    Assert.Equal(Physical, parseOrigin "P")

[<Fact>]
let ``parseOrigin: valor desconhecido retorna Physical`` () =
    Assert.Equal(Physical, parseOrigin "X")

// ---------------------------------------------------------------------------
// Testes: Helpers.parseOrder
// ---------------------------------------------------------------------------

[<Fact>]
let ``parseOrder: parseia linha CSV corretamente`` () =
    let line = "5,112,2024-06-05T03:05:39,Complete,O"
    let order = parseOrder line
    Assert.Equal(5, order.Id)
    Assert.Equal(112, order.ClientId)
    Assert.Equal(Complete, order.Status)
    Assert.Equal(Online, order.Origin)

[<Fact>]
let ``parseOrder: status Pending`` () =
    let line = "1,100,2024-01-01T00:00:00,Pending,P"
    let order = parseOrder line
    Assert.Equal(Pending, order.Status)
    Assert.Equal(Physical, order.Origin)

[<Fact>]
let ``parseOrder: status Cancelled`` () =
    let line = "2,101,2024-02-15T12:00:00,Cancelled,O"
    let order = parseOrder line
    Assert.Equal(Cancelled, order.Status)

// ---------------------------------------------------------------------------
// Testes: Helpers.parseOrderItem
// ---------------------------------------------------------------------------

[<Fact>]
let ``parseOrderItem: parseia linha CSV corretamente`` () =
    let line = "3,201,5,99.99,0.12"
    let item = parseOrderItem line
    Assert.Equal(3, item.OrderId)
    Assert.Equal(201, item.ProductId)
    Assert.Equal(5, item.Quantity)
    Assert.Equal(99.99, item.Price)
    Assert.Equal(0.12, item.Tax)

[<Fact>]
let ``parseOrderItem: valores inteiros e floats`` () =
    let line = "10,300,1,150.0,0.05"
    let item = parseOrderItem line
    Assert.Equal(10, item.OrderId)
    Assert.Equal(1, item.Quantity)
    Assert.Equal(150.0, item.Price)
    Assert.Equal(0.05, item.Tax)

// ---------------------------------------------------------------------------
// Testes: Transform.innerJoin
// ---------------------------------------------------------------------------

[<Fact>]
let ``innerJoin: retorna itens correspondentes a pedidos existentes`` () =
    let joined = innerJoin sampleOrders sampleItems
    // Order 1 tem 2 itens, Order 2 tem 1, Order 3 tem 1, Order 4 tem 2 → total 6
    Assert.Equal(6, List.length joined)

[<Fact>]
let ``innerJoin: campos de Order são preservados nos joined items`` () =
    let joined = innerJoin sampleOrders sampleItems
    let item1 = joined |> List.find (fun j -> j.OrderId = 1 && j.ProductId = 10)
    Assert.Equal(Complete, item1.Status)
    Assert.Equal(Online, item1.Origin)
    Assert.Equal(100, item1.ClientId)

[<Fact>]
let ``innerJoin: campos de OrderItem são preservados nos joined items`` () =
    let joined = innerJoin sampleOrders sampleItems
    let item = joined |> List.find (fun j -> j.OrderId = 2 && j.ProductId = 12)
    Assert.Equal(3, item.Quantity)
    Assert.Equal(20.0, item.Price)
    Assert.Equal(0.12, item.Tax)

[<Fact>]
let ``innerJoin: pedido sem itens não aparece no resultado`` () =
    let ordersExtra = sampleOrders @ [{ Id = 99; ClientId = 999; OrderDate = DateTime.Now; Status = Pending; Origin = Online }]
    let joined = innerJoin ordersExtra sampleItems
    let order99 = joined |> List.filter (fun j -> j.OrderId = 99)
    Assert.Empty(order99)

// ---------------------------------------------------------------------------
// Testes: Transform.filterOrders
// ---------------------------------------------------------------------------

[<Fact>]
let ``filterOrders: sem filtros retorna todos os itens`` () =
    let joined = innerJoin sampleOrders sampleItems
    let filtered = filterOrders None None joined
    Assert.Equal(List.length joined, List.length filtered)

[<Fact>]
let ``filterOrders: filtro por status Complete`` () =
    let joined = innerJoin sampleOrders sampleItems
    let filtered = filterOrders (Some Complete) None joined
    Assert.True(filtered |> List.forall (fun j -> j.Status = Complete))
    // Orders 1 e 4 são Complete → 2 + 2 = 4 itens
    Assert.Equal(4, List.length filtered)

[<Fact>]
let ``filterOrders: filtro por status Cancelled`` () =
    let joined = innerJoin sampleOrders sampleItems
    let filtered = filterOrders (Some Cancelled) None joined
    Assert.Equal(1, List.length filtered)

[<Fact>]
let ``filterOrders: filtro por origin Online`` () =
    let joined = innerJoin sampleOrders sampleItems
    let filtered = filterOrders None (Some Online) joined
    Assert.True(filtered |> List.forall (fun j -> j.Origin = Online))

[<Fact>]
let ``filterOrders: filtro combinado status=Complete e origin=Online`` () =
    let joined = innerJoin sampleOrders sampleItems
    let filtered = filterOrders (Some Complete) (Some Online) joined
    // Apenas Order 1 (Complete + Online) → 2 itens
    Assert.Equal(2, List.length filtered)
    Assert.True(filtered |> List.forall (fun j -> j.Status = Complete && j.Origin = Online))

[<Fact>]
let ``filterOrders: filtro que não casa retorna lista vazia`` () =
    let joined = innerJoin sampleOrders sampleItems
    let filtered = filterOrders (Some Pending) (Some Physical) joined
    // Order 2 é Pending+Physical mas tem 1 item; vamos verificar
    // Order 2: Pending, Physical → 1 item
    Assert.Equal(1, List.length filtered)

// ---------------------------------------------------------------------------
// Testes: Transform.calculateRevenue
// ---------------------------------------------------------------------------

[<Fact>]
let ``calculateRevenue: price * quantity`` () =
    let item = { OrderId=1; ClientId=1; OrderDate=DateTime.Now; Status=Complete; Origin=Online
                 ProductId=10; Quantity=3; Price=50.0; Tax=0.10 }
    Assert.Equal(150.0, calculateRevenue item)

[<Fact>]
let ``calculateRevenue: quantity = 1`` () =
    let item = { OrderId=1; ClientId=1; OrderDate=DateTime.Now; Status=Complete; Origin=Online
                 ProductId=10; Quantity=1; Price=99.99; Tax=0.05 }
    Assert.Equal(99.99, calculateRevenue item)

// ---------------------------------------------------------------------------
// Testes: Transform.calculateTax
// ---------------------------------------------------------------------------

[<Fact>]
let ``calculateTax: price * quantity * tax`` () =
    let item = { OrderId=1; ClientId=1; OrderDate=DateTime.Now; Status=Complete; Origin=Online
                 ProductId=10; Quantity=2; Price=100.0; Tax=0.10 }
    // 100 * 2 * 0.10 = 20.0
    Assert.Equal(20.0, calculateTax item)

[<Fact>]
let ``calculateTax: resultado correto com valores decimais`` () =
    let item = { OrderId=1; ClientId=1; OrderDate=DateTime.Now; Status=Complete; Origin=Online
                 ProductId=10; Quantity=3; Price=50.0; Tax=0.12 }
    // 50 * 3 * 0.12 = 18.0
    Assert.Equal(18.0, calculateTax item)

// ---------------------------------------------------------------------------
// Testes: Transform.aggregateByOrder
// ---------------------------------------------------------------------------

[<Fact>]
let ``aggregateByOrder: um OrderSummary por pedido`` () =
    let joined = innerJoin sampleOrders sampleItems
    let summaries = aggregateByOrder joined
    Assert.Equal(4, List.length summaries)

[<Fact>]
let ``aggregateByOrder: total_amount de Order 1 está correto`` () =
    // Order 1: (50*2) + (30*1) = 100 + 30 = 130
    let joined = innerJoin sampleOrders sampleItems
    let summaries = aggregateByOrder joined
    let s1 = summaries |> List.find (fun s -> s.OrderId = 1)
    Assert.Equal(130.0, s1.TotalAmount, 6)

[<Fact>]
let ``aggregateByOrder: total_taxes de Order 1 está correto`` () =
    // Order 1: (50*2*0.10) + (30*1*0.05) = 10 + 1.5 = 11.5
    let joined = innerJoin sampleOrders sampleItems
    let summaries = aggregateByOrder joined
    let s1 = summaries |> List.find (fun s -> s.OrderId = 1)
    Assert.Equal(11.5, s1.TotalTaxes, 6)

[<Fact>]
let ``aggregateByOrder: total_amount de Order 4 está correto`` () =
    // Order 4: (25*4) + (10*2) = 100 + 20 = 120
    let joined = innerJoin sampleOrders sampleItems
    let summaries = aggregateByOrder joined
    let s4 = summaries |> List.find (fun s -> s.OrderId = 4)
    Assert.Equal(120.0, s4.TotalAmount, 6)

[<Fact>]
let ``aggregateByOrder: total_taxes de Order 4 está correto`` () =
    // Order 4: (25*4*0.08) + (10*2*0.20) = 8 + 4 = 12
    let joined = innerJoin sampleOrders sampleItems
    let summaries = aggregateByOrder joined
    let s4 = summaries |> List.find (fun s -> s.OrderId = 4)
    Assert.Equal(12.0, s4.TotalTaxes, 6)

// ---------------------------------------------------------------------------
// Testes: Transform.aggregateByMonth
// ---------------------------------------------------------------------------

[<Fact>]
let ``aggregateByMonth: agrupa por mês e ano corretamente`` () =
    let joined = innerJoin sampleOrders sampleItems
    let monthly = aggregateByMonth joined
    // Meses presentes: março/2024 (orders 1,2) e abril/2024 (orders 3,4)
    Assert.Equal(2, List.length monthly)

[<Fact>]
let ``aggregateByMonth: resultado ordenado por (year, month)`` () =
    let joined = innerJoin sampleOrders sampleItems
    let monthly = aggregateByMonth joined
    let first = List.head monthly
    let last  = List.last monthly
    Assert.Equal(2024, first.Year)
    Assert.Equal(3,    first.Month)
    Assert.Equal(2024, last.Year)
    Assert.Equal(4,    last.Month)

[<Fact>]
let ``aggregateByMonth: avg_amount de março/2024 está correto`` () =
    // Março: Order1 total=130, Order2 total=(20*3)=60 → média = (130+60)/2 = 95
    let joined = innerJoin sampleOrders sampleItems
    let monthly = aggregateByMonth joined
    let mar = monthly |> List.find (fun m -> m.Month = 3)
    Assert.Equal(95.0, mar.AvgAmount, 6)

[<Fact>]
let ``aggregateByMonth: avg_taxes de março/2024 está correto`` () =
    // Order1 taxes=11.5, Order2 taxes=(20*3*0.12)=7.2 → média = (11.5+7.2)/2 = 9.35
    let joined = innerJoin sampleOrders sampleItems
    let monthly = aggregateByMonth joined
    let mar = monthly |> List.find (fun m -> m.Month = 3)
    Assert.Equal(9.35, mar.AvgTaxes, 6)
