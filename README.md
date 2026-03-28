# ETL Project — F# / Programação Funcional

Pipeline ETL em F# para a disciplina de Programação Funcional do Insper (2026-1).

## Pré-requisitos

- .NET 10 SDK

## Comandos rápidos

```bash
# Build
dotnet build src/EtlProject/EtlProject.fsproj

# Executar (todos os pedidos)
dotnet run --project src/EtlProject/EtlProject.fsproj

# Executar com filtros
dotnet run --project src/EtlProject/EtlProject.fsproj -- --status Complete --origin O

# Testes
dotnet test tests/EtlProject.Tests/EtlProject.Tests.fsproj
```

> Execute sempre a partir da raiz do repositório.

## Saídas geradas

| Arquivo | Descrição |
|---------|-----------|
| `saida/order_summary.csv` | `order_id`, `total_amount`, `total_taxes` por pedido |
| `saida/monthly_average.csv` | `year`, `month`, `avg_amount`, `avg_taxes` por mês |

Consulte `RELATORIO.md` para a documentação completa.
