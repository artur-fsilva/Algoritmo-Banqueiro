# Algoritmo do Banqueiro em C# (Multithread)

Este repositório contém a implementação do **Algoritmo do Banqueiro (Banker's Algorithm)**, conforme apresentado por Silberschatz, Galvin e Gagne em *Fundamentos de Sistemas Operacionais*.

## Objetivo

Simular a alocação segura de recursos em um sistema com múltiplos clientes (threads), evitando deadlock por meio da verificação de estado seguro antes de conceder requisições.

## Requisitos do trabalho atendidos

- 5 clientes (threads)
- 3 tipos de recursos
- Estruturas de dados:
  - `available[]`
  - `maximum[][]`
  - `allocation[][]`
  - `need[][]`
- Funções implementadas:
  - `request_resources(int customer_num, int request[])`
  - `release_resources(int customer_num, int release[])`
- Uso de lock/mutex para evitar condição de corrida
- Algoritmo de segurança do banqueiro
- Saída com solicitações, aceitações/negações, liberações e estado atual

## Estrutura do projeto

- `Program.cs`: implementação completa da simulação e do algoritmo.
- `trabalho so.csproj`: arquivo de configuração do projeto .NET.

## Pré-requisitos

- .NET SDK instalado (versão 8 ou superior, ou compatível com o projeto).

Para verificar a instalação:

```bash
dotnet --version
```

## Como compilar

No diretório do projeto, execute:

```bash
dotnet build
```

## Como executar

No diretório do projeto, execute:

```bash
dotnet run
```

## Saída esperada

Durante a execução, o programa mostra no console:

- Requisições de recursos de cada cliente
- Requisições aceitas ou negadas
- Liberações de recursos
- Estado atual de:
  - `available`
  - `allocation`
  - `need`

## Observações

- A execução é não determinística, pois usa números aleatórios e múltiplas threads.
- O estado seguro é sempre verificado antes de conceder recursos.
- No fim da simulação, há uma explicação didática de como o algoritmo evita deadlock.




