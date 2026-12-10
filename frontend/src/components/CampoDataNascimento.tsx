import { useEffect, useState } from 'react'

/** ISO (AAAA-MM-DD) → DD/MM/AAAA. */
function isoParaBr(iso: string): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso)
  return m ? `${m[3]}/${m[2]}/${m[1]}` : ''
}

/** Aplica a máscara DD/MM/AAAA enquanto a pessoa digita só números. */
function mascarar(texto: string): string {
  const d = texto.replace(/\D/g, '').slice(0, 8)
  if (d.length <= 2) return d
  if (d.length <= 4) return `${d.slice(0, 2)}/${d.slice(2)}`
  return `${d.slice(0, 2)}/${d.slice(2, 4)}/${d.slice(4)}`
}

/** DD/MM/AAAA completo e válido → ISO; senão, null. */
function brParaIso(br: string): string | null {
  const m = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(br)
  if (!m) return null
  const [dia, mes, ano] = [Number(m[1]), Number(m[2]), Number(m[3])]
  const data = new Date(Date.UTC(ano, mes - 1, dia))
  const valida = data.getUTCFullYear() === ano && data.getUTCMonth() === mes - 1 && data.getUTCDate() === dia
  if (!valida || ano < 1900 || data > new Date()) return null
  return `${m[3]}-${m[2]}-${m[1]}`
}

interface Props {
  /** Valor em ISO (AAAA-MM-DD) ou vazio. */
  value: string
  onChange: (iso: string) => void
}

/**
 * Data de nascimento digitada como DD/MM/AAAA, com teclado numérico no celular.
 * Evita o seletor nativo de data, que no celular abre no ano atual e fica desalinhado.
 */
export function CampoDataNascimento({ value, onChange }: Props) {
  const [texto, setTexto] = useState(() => isoParaBr(value))

  useEffect(() => {
    // Acompanha mudanças vindas de fora (rascunho restaurado, formulário limpo).
    const atual = brParaIso(texto) ?? ''
    if (value !== atual && (value !== '' || atual !== '')) setTexto(isoParaBr(value))
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [value])

  const completo = texto.length === 10
  const invalido = completo && brParaIso(texto) === null

  return (
    <>
      <input
        type="text"
        inputMode="numeric"
        autoComplete="bday"
        placeholder="DD/MM/AAAA"
        maxLength={10}
        value={texto}
        aria-invalid={invalido || undefined}
        onChange={(e) => {
          const novo = mascarar(e.target.value)
          setTexto(novo)
          onChange(brParaIso(novo) ?? '')
        }}
      />
      {invalido && <span className="field-error">Data inválida</span>}
    </>
  )
}
