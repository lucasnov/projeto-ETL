/// Módulo de funções auxiliares de parsing (puras).
/// Converte linhas de texto CSV em Records tipados.
module Helpers

open Types

/// Converte uma string de status para o tipo Status.
/// Retorna Pending caso a string não corresponda a nenhum valor conhecido.
/// <param name="s">String lida do CSV (ex: "Complete", "Cancelled").</param>
/// <returns>Valor do Discriminated Union Status.</returns>
let parseStatus (s: string) : Status =
    match s.Trim() with
    | "Complete"  -> Complete
    | "Cancelled" -> Cancelled
    | _           -> Pending

/// Converte uma string de origem para o tipo Origin.
/// Retorna Physical caso a string não seja "O".
/// <param name="s">String lida do CSV: "P" para Physical, "O" para Online.</param>
/// <returns>Valor do Discriminated Union Origin.</returns>
let parseOrigin (s: string) : Origin =
    match s.Trim() with
    | "O" -> Online
    | _   -> Physical

/// Faz o parsing de uma linha CSV da tabela Order e retorna um Record Order.
/// Espera os campos na ordem: id,client_id,order_date,status,origin.
/// <param name="line">Linha CSV sem o cabeçalho.</param>
/// <returns>Record Order com todos os campos convertidos para seus tipos nativos.</returns>
let parseOrder (line: string) : Order =
    let parts = line.Split(',')
    { Id        = int parts.[0]
      ClientId  = int parts.[1]
      OrderDate = System.DateTime.Parse(parts.[2])
      Status    = parseStatus parts.[3]
      Origin    = parseOrigin parts.[4] }

/// Faz o parsing de uma linha CSV da tabela OrderItem e retorna um Record OrderItem.
/// Espera os campos na ordem: order_id,product_id,quantity,price,tax.
/// <param name="line">Linha CSV sem o cabeçalho.</param>
/// <returns>Record OrderItem com todos os campos convertidos para seus tipos nativos.</returns>
let parseOrderItem (line: string) : OrderItem =
    let parts = line.Split(',')
    { OrderId   = int   parts.[0]
      ProductId = int   parts.[1]
      Quantity  = int   parts.[2]
      Price     = float parts.[3]
      Tax       = float parts.[4] }
