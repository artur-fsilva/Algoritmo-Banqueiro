using System;
using System.Threading;

namespace TrabalhoSO;

internal static class Program
{
    private const int QuantidadeClientes = 5;
    private const int QuantidadeTiposRecurso = 3;
    private const int IteracoesPorCliente = 10;

    private static void Main()
    {
        // Recursos disponíveis inicialmente no sistema (3 tipos de recursos).
        int[] recursosDisponiveisIniciais = { 10, 5, 7 };

        // Matriz maximum[cliente][recurso]: demanda máxima de cada cliente.
        int[,] maximo =
        {
            { 7, 5, 3 },
            { 3, 2, 2 },
            { 9, 0, 2 },
            { 2, 2, 2 },
            { 4, 3, 3 }
        };

        Bank banco = new(recursosDisponiveisIniciais, maximo);

        Console.WriteLine("=== Simulação do Algoritmo do Banqueiro ===");
        Console.WriteLine($"Clientes: {QuantidadeClientes} | Tipos de recursos: {QuantidadeTiposRecurso}");
        banco.PrintState();

        Thread[] threads = new Thread[QuantidadeClientes];

        for (int cliente = 0; cliente < QuantidadeClientes; cliente++)
        {
            int idCliente = cliente;
            threads[cliente] = new Thread(() => CustomerWorker(banco, idCliente))
            {
                Name = $"Cliente-{idCliente}"
            };
            threads[cliente].Start();
        }

        foreach (Thread thread in threads)
        {
            thread.Join();
        }

        Console.WriteLine("\n=== Simulação encerrada ===");
        banco.PrintState();
        PrintDidacticExplanation();
    }

    private static void CustomerWorker(Bank banco, int cliente)
    {
        Random aleatorio = new(unchecked(Environment.TickCount * 31 + cliente * 997));

        for (int iteracao = 1; iteracao <= IteracoesPorCliente; iteracao++)
        {
            int[] instantaneoNecessidade = banco.GetNeedSnapshot(cliente);
            int[] requisicao = BuildRandomRequest(aleatorio, instantaneoNecessidade);

            if (!IsAllZero(requisicao))
            {
                banco.RequestResources(cliente, requisicao);
            }

            Thread.Sleep(aleatorio.Next(150, 500));

            int[] instantaneoAlocacao = banco.GetAllocationSnapshot(cliente);
            int[] liberacao = BuildRandomRelease(aleatorio, instantaneoAlocacao);

            if (!IsAllZero(liberacao))
            {
                banco.ReleaseResources(cliente, liberacao);
            }

            Thread.Sleep(aleatorio.Next(100, 350));
        }

        // Ao final do loop, o cliente libera tudo que ainda estiver alocado.
        int[] alocacaoFinal = banco.GetAllocationSnapshot(cliente);
        if (!IsAllZero(alocacaoFinal))
        {
            banco.ReleaseResources(cliente, alocacaoFinal);
        }

        Console.WriteLine($"[{Thread.CurrentThread.Name}] terminou sua execução.");
    }

    private static int[] BuildRandomRequest(Random aleatorio, int[] necessidade)
    {
        int[] requisicao = new int[QuantidadeTiposRecurso];
        for (int r = 0; r < QuantidadeTiposRecurso; r++)
        {
            requisicao[r] = necessidade[r] == 0 ? 0 : aleatorio.Next(0, necessidade[r] + 1);
        }

        return requisicao;
    }

    private static int[] BuildRandomRelease(Random aleatorio, int[] alocacao)
    {
        int[] liberacao = new int[QuantidadeTiposRecurso];
        for (int r = 0; r < QuantidadeTiposRecurso; r++)
        {
            liberacao[r] = alocacao[r] == 0 ? 0 : aleatorio.Next(0, alocacao[r] + 1);
        }

        return liberacao;
    }

    private static bool IsAllZero(int[] valores)
    {
        foreach (int valor in valores)
        {
            if (valor != 0)
            {
                return false;
            }
        }

        return true;
    }

    private static void PrintDidacticExplanation()
    {
        Console.WriteLine("\n=== Como o algoritmo evita deadlock (explicação simples) ===");
        Console.WriteLine("1) Sempre que um cliente pede recursos, o sistema NÃO concede direto.");
        Console.WriteLine("2) Ele simula a concessão e roda o teste de segurança.");
        Console.WriteLine("3) Se existir uma ordem em que todos os clientes conseguem terminar, o estado é seguro e o pedido é aceito.");
        Console.WriteLine("4) Se não existir essa ordem, o pedido é negado naquele momento.");
        Console.WriteLine("5) Assim, o sistema evita entrar em um estado onde todos ficam esperando para sempre (deadlock).");
    }
}

internal sealed class Bank
{
    private readonly object _trava = new();
    private readonly int[] _disponivel;
    private readonly int[,] _maximo;
    private readonly int[,] _alocacao;
    private readonly int[,] _necessidade;

    public Bank(int[] disponivel, int[,] maximo)
    {
        _disponivel = (int[])disponivel.Clone();
        _maximo = (int[,])maximo.Clone();
        _alocacao = new int[_maximo.GetLength(0), _maximo.GetLength(1)];
        _necessidade = (int[,])maximo.Clone();
    }

    // request_resources(int customer_num, int request[])
    public bool RequestResources(int numeroCliente, int[] requisicao)
    {
        lock (_trava)
        {
            Console.WriteLine($"\n[REQUEST] Cliente {numeroCliente} solicita [{string.Join(", ", requisicao)}]");

            for (int r = 0; r < _disponivel.Length; r++)
            {
                if (requisicao[r] > _necessidade[numeroCliente, r])
                {
                    Console.WriteLine($"[DENY] Pedido excede necessidade do cliente {numeroCliente}.");
                    PrintState();
                    return false;
                }

                if (requisicao[r] > _disponivel[r])
                {
                    Console.WriteLine($"[DENY] Recursos insuficientes no momento para cliente {numeroCliente}.");
                    PrintState();
                    return false;
                }
            }

            // Alocação provisória para testar segurança.
            for (int r = 0; r < _disponivel.Length; r++)
            {
                _disponivel[r] -= requisicao[r];
                _alocacao[numeroCliente, r] += requisicao[r];
                _necessidade[numeroCliente, r] -= requisicao[r];
            }

            if (IsSafeState())
            {
                Console.WriteLine($"[GRANT] Pedido do cliente {numeroCliente} foi aceito.");
                PrintState();
                return true;
            }

            // Rollback se o estado ficar inseguro.
            for (int r = 0; r < _disponivel.Length; r++)
            {
                _disponivel[r] += requisicao[r];
                _alocacao[numeroCliente, r] -= requisicao[r];
                _necessidade[numeroCliente, r] += requisicao[r];
            }

            Console.WriteLine($"[DENY] Pedido do cliente {numeroCliente} negado (estado inseguro).");
            PrintState();
            return false;
        }
    }

    // release_resources(int customer_num, int release[])
    public void ReleaseResources(int numeroCliente, int[] liberacao)
    {
        lock (_trava)
        {
            Console.WriteLine($"\n[RELEASE] Cliente {numeroCliente} libera [{string.Join(", ", liberacao)}]");

            for (int r = 0; r < _disponivel.Length; r++)
            {
                int liberacaoValida = Math.Min(liberacao[r], _alocacao[numeroCliente, r]);
                _alocacao[numeroCliente, r] -= liberacaoValida;
                _disponivel[r] += liberacaoValida;
                _necessidade[numeroCliente, r] += liberacaoValida;
            }

            PrintState();
        }
    }

    public int[] GetNeedSnapshot(int numeroCliente)
    {
        lock (_trava)
        {
            int[] instantaneo = new int[_disponivel.Length];
            for (int r = 0; r < _disponivel.Length; r++)
            {
                instantaneo[r] = _necessidade[numeroCliente, r];
            }

            return instantaneo;
        }
    }

    public int[] GetAllocationSnapshot(int numeroCliente)
    {
        lock (_trava)
        {
            int[] instantaneo = new int[_disponivel.Length];
            for (int r = 0; r < _disponivel.Length; r++)
            {
                instantaneo[r] = _alocacao[numeroCliente, r];
            }

            return instantaneo;
        }
    }

    public void PrintState()
    {
        lock (_trava)
        {
            Console.WriteLine("Estado atual:");
            Console.WriteLine($"available: [{string.Join(", ", _disponivel)}]");

            Console.WriteLine("allocation:");
            PrintMatrix(_alocacao);

            Console.WriteLine("need:");
            PrintMatrix(_necessidade);
        }
    }

    // Algoritmo de segurança do banqueiro.
    private bool IsSafeState()
    {
        int clientes = _maximo.GetLength(0);
        int recursos = _maximo.GetLength(1);

        int[] trabalho = (int[])_disponivel.Clone();
        bool[] finalizado = new bool[clientes];
        int quantidadeFinalizados = 0;

        bool houveProgresso;
        do
        {
            houveProgresso = false;

            for (int c = 0; c < clientes; c++)
            {
                if (finalizado[c])
                {
                    continue;
                }

                bool podeFinalizar = true;
                for (int r = 0; r < recursos; r++)
                {
                    if (_necessidade[c, r] > trabalho[r])
                    {
                        podeFinalizar = false;
                        break;
                    }
                }

                if (!podeFinalizar)
                {
                    continue;
                }

                for (int r = 0; r < recursos; r++)
                {
                    trabalho[r] += _alocacao[c, r];
                }

                finalizado[c] = true;
                quantidadeFinalizados++;
                houveProgresso = true;
            }
        } while (houveProgresso);

        return quantidadeFinalizados == clientes;
    }

    private static void PrintMatrix(int[,] matriz)
    {
        int linhas = matriz.GetLength(0);
        int colunas = matriz.GetLength(1);

        for (int i = 0; i < linhas; i++)
        {
            int[] linha = new int[colunas];
            for (int j = 0; j < colunas; j++)
            {
                linha[j] = matriz[i, j];
            }

            Console.WriteLine($"  C{i}: [{string.Join(", ", linha)}]");
        }
    }
}
