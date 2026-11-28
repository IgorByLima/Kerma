import api from './client';

export interface TicketImpressao {
  codigo: string;
  nomeItem: string;
  eventoNome: string;
  numeroTicket: number;
  totalTickets: number;
}

export async function imprimirTickets(tickets: TicketImpressao[]): Promise<void> {
  // Chama o agente local que roda na máquina do caixa
  const payload = {
    tickets: tickets.map(t => ({
      codigo: t.codigo,
      nomeItem: t.nomeItem,
      eventoNome: t.eventoNome,
    }))
  };

  try {
    await fetch('http://localhost:5100/imprimir', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    });
  } catch {
    throw new Error('Agente de impressão não encontrado. Verifique se o kerma.agente está rodando.');
  }
}
// Mantemos essas funções para compatibilidade com CaixaPage
export function impressoraConectada(): boolean {
  return true; // sempre true — impressora gerenciada pelo backend
}

export function desconectarImpressora(): void {
  // não necessário — backend gerencia a conexão
}

export async function conectarImpressora(): Promise<string> {
  return 'HPRT MPT-II'; // backend gerencia a conexão
}