import { AlertOctagon, AlertTriangle, Info, ShieldCheck } from 'lucide-react'
import type { AlertaAnamnese, NivelAlerta } from '../api/types'

const NIVEL: Record<NivelAlerta, { rotulo: string; classe: string; Icone: typeof Info }> = {
  Impede: { rotulo: 'Impede', classe: 'alerta-impede', Icone: AlertOctagon },
  Atencao: { rotulo: 'Atenção', classe: 'alerta-atencao', Icone: AlertTriangle },
  Informativo: { rotulo: 'Info', classe: 'alerta-info', Icone: Info },
}

/** Selo compacto para a fila: "1 impede · 2 atenção". Nada quando não há alerta relevante. */
export function SeloAlertas({ impede, atencao }: { impede?: number | null; atencao?: number | null }) {
  if (!impede && !atencao) return null
  return (
    <span className="selo-alertas">
      {!!impede && <span className="selo selo-impede"><AlertOctagon size={13} aria-hidden /> {impede} impede</span>}
      {!!atencao && <span className="selo selo-atencao"><AlertTriangle size={13} aria-hidden /> {atencao} atenção</span>}
    </span>
  )
}

/**
 * Bloco de alertas de contraindicação no detalhe da triagem (#54).
 * O sistema só alerta: a decisão de agendar ou recusar continua com o profissional.
 */
export function BlocoAlertas({ alertas }: { alertas: AlertaAnamnese[] }) {
  if (alertas.length === 0) {
    return (
      <div className="alertas alertas-vazio">
        <ShieldCheck size={18} strokeWidth={1.75} aria-hidden />
        <span>Nenhuma contraindicação encontrada na anamnese.</span>
      </div>
    )
  }
  return (
    <div className="alertas">
      <div className="alertas-head">
        <strong>Alertas da anamnese</strong>
        <small className="muted">O sistema só alerta. A decisão é do profissional.</small>
      </div>
      <ul>
        {alertas.map((a) => {
          const n = NIVEL[a.nivel]
          return (
            <li key={a.titulo} className={n.classe}>
              <n.Icone size={17} strokeWidth={1.9} aria-hidden className="alerta-icone" />
              <div>
                <span className="alerta-titulo">{a.titulo}</span>
                <span className="alerta-nivel">{n.rotulo}</span>
                <p>{a.mensagem}</p>
              </div>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
