# Relatório do Projeto ETL em F#

**Disciplina:** Programação Funcional — Insper 2026-1
**Alunos:** Lucas Novais e Gustavo Mendes

---

## 1. Ideia Geral

O projeto implementa um pipeline ETL (*Extract, Transform, Load*) em F# que:

1. **Extrai** dados de dois arquivos CSV (`fonte/order.csv` e `fonte/order_item.csv`).
2. **Transforma** os dados: realiza um inner join das tabelas, filtra por `status` e/ou `origin`, e calcula a receita e impostos totais por pedido.
3. **Carrega** os resultados em arquivos CSV na pasta `saida/`.

A saída principal contém, por pedido: `order_id`, `total_amount` (somatório de `price × quantity`) e `total_taxes` (somatório de `price × quantity × tax`). A saída adicional contém a média de receita e impostos agrupada por mês e ano.

---

## 2. Estrutura do Projeto

```
projeto-ETL/
├── fonte/                          # CSVs de entrada (não modificar)
│   ├── order.csv
│   └── order_item.csv
├── saida/                          # Gerada automaticamente em runtime
│   ├── order_summary.csv           # Saída principal
│   └── monthly_average.csv        # Saída adicional (Opcional 6)
├── src/
│   └── EtlProject/
│       ├── EtlProject.fsproj       # Definição do projeto .NET
│       ├── Types.fs                # Records e Discriminated Unions
│       ├── Helpers.fs              # Parsing CSV → Record (puro)
│       ├── Extract.fs              # Leitura de arquivos (impuro)
│       ├── Transform.fs            # Transformações funcionais (puro)
│       ├── Load.fs                 # Escrita de arquivos (impuro)
│       └── Program.fs              # Entry point e orquestração (impuro)
├── tests/
│   └── EtlProject.Tests/
│       ├── EtlProject.Tests.fsproj
│       └── TransformTests.fs       # 36 testes das funções puras
├── RELATORIO.md
└── README.md
```

**Separação puro/impuro:**
- **Puro:** `Types.fs`, `Helpers.fs`, `Transform.fs` — sem I/O, sem estado mutável.
- **Impuro:** `Extract.fs`, `Load.fs`, `Program.fs` — realizam leitura/escrita de disco.

---

## 3. Lógica das Transformações

### 3.1 Inner Join

A função `innerJoin` em `Transform.fs` cruza as listas de `Order` e `OrderItem` sem uso de banco de dados. Para cada pedido, filtra os itens cujo `order_id` corresponde ao `id` do pedido e produz um `JoinedOrderItem` com os campos combinados:

```fsharp
orders
|> List.collect (fun order ->
    items
    |> List.filter (fun item -> item.OrderId = order.Id)
    |> List.map    (fun item -> { ...campos de order e item... }))
```

### 3.2 Filtro

`filterOrders` aplica filtros opcionais de `Status` e `Origin` usando `List.filter`:

```fsharp
items |> List.filter (fun item ->
    statusMatch item.Status statusOpt && originMatch item.Origin originOpt)
```

### 3.3 Agregação por Pedido

`aggregateByOrder` usa `List.groupBy` para agrupar os itens joined por `order_id`, depois `List.map` e `List.fold` para somar receitas e impostos:

- `total_amount = Σ (price × quantity)`
- `total_taxes  = Σ (price × quantity × tax)`

### 3.4 Média Mensal

`aggregateByMonth` opera em duas etapas:

1. Agrupa por `(orderId, year, month)` → total por pedido.
2. Agrupa por `(year, month)` → média dos totais por período.

Usa `List.fold` para somar e divide pelo número de pedidos no período.

---

## 4. Etapas do ETL

### Extract

`Extract.fs` define três funções impuras:

- `readCsv path` — lê todas as linhas do arquivo e descarta o cabeçalho com `List.tail`.
- `extractOrders path` — aplica `List.map parseOrder` sobre as linhas.
- `extractOrderItems path` — aplica `List.map parseOrderItem` sobre as linhas.

### Transform

`Transform.fs` é totalmente puro. O pipeline de transformação é:

```
innerJoin → filterOrders → aggregateByOrder (saída principal)
                        └→ aggregateByMonth  (saída adicional)
```

Uso explícito de `List.map`, `List.filter` e `List.fold` conforme exigido.

### Load

`Load.fs` define funções impuras que:

- Criam o diretório `saida/` se não existir.
- Serializam os Records em strings CSV formatadas com 2 casas decimais.
- Escrevem os arquivos com `System.IO.File.WriteAllLines`.

---

## 5. Como Executar

### Build

```bash
dotnet build src/EtlProject/EtlProject.fsproj
```

### Executar sem filtros (todos os pedidos)

```bash
dotnet run --project src/EtlProject/EtlProject.fsproj
```

### Executar com filtros

```bash
# Somente pedidos Complete e Online
dotnet run --project src/EtlProject/EtlProject.fsproj -- --status Complete --origin O

# Somente pedidos Pending
dotnet run --project src/EtlProject/EtlProject.fsproj -- --status Pending

# Somente pedidos físicos
dotnet run --project src/EtlProject/EtlProject.fsproj -- --origin P
```

**Obs.:** executar sempre a partir da raiz do repositório, para que os caminhos relativos `fonte/` e `saida/` sejam resolvidos corretamente.

Valores aceitos para `--status`: `Complete`, `Pending`, `Cancelled` (case-insensitive).
Valores aceitos para `--origin`: `O` / `online`, `P` / `physical` (case-insensitive).

---

## 6. Como Testar

```bash
dotnet test tests/EtlProject.Tests/EtlProject.Tests.fsproj
```

**Resultado esperado:** 36 testes aprovados, 0 falhas.

Os testes cobrem:
- `parseStatus` — todos os valores e caso default.
- `parseOrigin` — "O", "P" e valor desconhecido.
- `parseOrder` e `parseOrderItem` — parsing correto de linhas CSV.
- `innerJoin` — cardinalidade, preservação de campos de Order e OrderItem, pedido sem itens.
- `filterOrders` — sem filtro, por status, por origin, combinado, sem resultado.
- `calculateRevenue` e `calculateTax` — cálculos com valores fixos conhecidos.
- `aggregateByOrder` — número de summaries, `total_amount` e `total_taxes` para pedidos concretos.
- `aggregateByMonth` — número de períodos, ordenação, `avg_amount` e `avg_taxes` calculados manualmente.

---

## 7. Requisitos Atendidos

### Obrigatórios

| # | Requisito | Como foi atendido |
|---|-----------|-------------------|
| 1 | Projeto em F# | Todo o código é F# com projeto `.fsproj`. |
| 2 | Usar `map`, `fold` e `filter` | Usados explicitamente em `Transform.fs` em `aggregateByOrder`, `aggregateByMonth`, `innerJoin` e `filterOrders`. |
| 3 | Funções de leitura/escrita CSV | `Extract.fs`: `readCsv`, `extractOrders`, `extractOrderItems`. `Load.fs`: `writeCsv`, `saveOrderSummaries`, `saveMonthlyAverages`. |
| 4 | Separar funções puras e impuras | Puras: `Helpers.fs`, `Transform.fs`. Impuras: `Extract.fs`, `Load.fs`, `Program.fs`. |
| 5 | Listas de Records | Dados carregados em `Order list` e `OrderItem list`; resultado do join em `JoinedOrderItem list`. |
| 6 | Helper Functions para parsing | `parseOrder`, `parseOrderItem`, `parseStatus`, `parseOrigin` em `Helpers.fs`. |
| 7 | Relatório do projeto | Este documento. |

### Opcionais

| # | Requisito | Como foi atendido |
|---|-----------|-------------------|
| 3 | Inner join em F# | `Transform.innerJoin` realiza o join em memória usando `List.collect` + `List.filter` + `List.map`. |
| 4 | Projeto .NET com `.fsproj` | `src/EtlProject/EtlProject.fsproj` com ordem de compilação correta dos arquivos. |
| 5 | Docstrings em todas as funções | Todos os tipos e funções documentados com `///` XML doc comments. |
| 6 | Saída adicional por mês/ano | `saida/monthly_average.csv` gerado por `Transform.aggregateByMonth` e `Load.saveMonthlyAverages`. |
| 7 | Testes completos para funções puras | `tests/EtlProject.Tests/TransformTests.fs` com 36 testes xUnit cobrindo `Helpers` e `Transform`. |

---

## 8. Uso de IA Generativa

Este projeto foi desenvolvido com auxílio de IA Generativa (**Claude Code / Claude Sonnet 4.6**, da Anthropic) para geração de documentação e testes.
