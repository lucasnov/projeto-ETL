/// Módulo de tipos do projeto ETL.
/// Define todos os Records e Discriminated Unions utilizados nas etapas Extract, Transform e Load.
module Types

/// Status possível de um pedido.
type Status =
    | Pending
    | Complete
    | Cancelled

/// Origem de um pedido: Physical (loja física) ou Online (web).
type Origin =
    | Physical
    | Online

/// Representa um pedido extraído da tabela Order.
type Order = {
    /// Chave primária do pedido.
    Id: int
    /// Identificador do cliente.
    ClientId: int
    /// Data e hora em que o pedido foi realizado.
    OrderDate: System.DateTime
    /// Status atual do pedido.
    Status: Status
    /// Canal de origem do pedido.
    Origin: Origin
}

/// Representa um item de pedido extraído da tabela OrderItem.
type OrderItem = {
    /// FK referenciando Order.Id.
    OrderId: int
    /// Identificador do produto (PK composta com OrderId).
    ProductId: int
    /// Quantidade comprada.
    Quantity: int
    /// Preço unitário no momento da compra.
    Price: float
    /// Alíquota de imposto em formato percentual (ex: 0.12 = 12%).
    Tax: float
}

/// Resultado do inner join entre Order e OrderItem.
/// Contém todos os campos necessários para as transformações.
type JoinedOrderItem = {
    /// Identificador do pedido.
    OrderId: int
    /// Identificador do cliente.
    ClientId: int
    /// Data do pedido (usada para agrupamentos mensais).
    OrderDate: System.DateTime
    /// Status do pedido.
    Status: Status
    /// Origem do pedido.
    Origin: Origin
    /// Identificador do produto.
    ProductId: int
    /// Quantidade comprada.
    Quantity: int
    /// Preço unitário.
    Price: float
    /// Alíquota de imposto.
    Tax: float
}

/// Resumo financeiro de um pedido: saída principal do ETL.
type OrderSummary = {
    /// Identificador do pedido.
    OrderId: int
    /// Somatório de (price * quantity) para todos os itens do pedido.
    TotalAmount: float
    /// Somatório de (price * quantity * tax) para todos os itens do pedido.
    TotalTaxes: float
}

/// Média de receita e impostos agrupada por mês e ano (saída adicional — Opcional 6).
type MonthlyAverage = {
    /// Ano do agrupamento.
    Year: int
    /// Mês do agrupamento.
    Month: int
    /// Média de total_amount dos pedidos no período.
    AvgAmount: float
    /// Média de total_taxes dos pedidos no período.
    AvgTaxes: float
}
