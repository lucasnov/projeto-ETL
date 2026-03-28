/// Módulo de extração de dados (impuro).
/// Contém funções que realizam leitura de arquivos CSV e retornam listas de Records.
/// As funções deste módulo produzem side effects (I/O de disco).
module Extract

open Types
open Helpers

/// Lê um arquivo CSV e retorna as linhas de dados (sem o cabeçalho).
/// <param name="path">Caminho para o arquivo CSV.</param>
/// <returns>Lista de strings, uma por linha de dados.</returns>
let readCsv (path: string) : string list =
    System.IO.File.ReadAllLines(path)
    |> Array.toList
    |> List.tail

/// Extrai todos os pedidos de um arquivo CSV e os converte em Records Order.
/// Utiliza readCsv para leitura e List.map com parseOrder para o parsing.
/// <param name="path">Caminho para o arquivo order.csv.</param>
/// <returns>Lista de Records Order.</returns>
let extractOrders (path: string) : Order list =
    readCsv path |> List.map parseOrder

/// Extrai todos os itens de pedido de um arquivo CSV e os converte em Records OrderItem.
/// Utiliza readCsv para leitura e List.map com parseOrderItem para o parsing.
/// <param name="path">Caminho para o arquivo order_item.csv.</param>
/// <returns>Lista de Records OrderItem.</returns>
let extractOrderItems (path: string) : OrderItem list =
    readCsv path |> List.map parseOrderItem
