import { useState } from 'react'
import { lgpdApi } from '../api/services'
import { mensagemErro } from '../api/client'
import type { AcessoPacienteDto, PacienteDto } from '../api/types'
import { formatarDataHora } from '../lib/format'
import { Card, EmptyState, Field } from './ui'
import { Modal } from './Modal'
import { useToast } from './Toast'

const ROTULO_ACAO: Record<string, string> = {
  AcessoAnamnese: 'Abriu a anamnese',
  AcessoFotos: 'Viu as fotos',
  ExportacaoLGPD: 'Exportou os dados',
  AnonimizacaoLGPD: 'Anonimizou a paciente',
}

const ANONIMIZADO = '[ANONIMIZADO]'

/** Direitos da paciente (LGPD): exportar os dados, ver quem acessou e anonimizar. Só Admin. */
export function LgpdPaciente({ paciente, onAnonimizado }: { paciente: PacienteDto; onAnonimizado: () => void }) {
  const toast = useToast()
  const [acessos, setAcessos] = useState<AcessoPacienteDto[] | null>(null)
  const [carregandoAcessos, setCarregandoAcessos] = useState(false)
  const [exportando, setExportando] = useState(false)
  const [modal, setModal] = useState(false)
  const [motivo, setMotivo] = useState('')
  const [confirmacao, setConfirmacao] = useState('')
  const [anonimizando, setAnonimizando] = useState(false)
  const jaAnonimizado = paciente.nome === ANONIMIZADO

  const carregarAcessos = () => {
    setCarregandoAcessos(true)
    lgpdApi.acessos(paciente.id)
      .then((r) => setAcessos(r.data))
      .catch((e) => toast.erro(mensagemErro(e)))
      .finally(() => setCarregandoAcessos(false))
  }

  const exportar = async () => {
    setExportando(true)
    try {
      const r = await lgpdApi.exportar(paciente.id)
      const blob = new Blob([JSON.stringify(r.data, null, 2)], { type: 'application/json' })
      const url = URL.createObjectURL(blob)
      const a = document.createElement('a')
      const nome = paciente.nome.toLowerCase().normalize('NFD').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')
      a.href = url
      a.download = `dados-${nome || 'paciente'}.json`
      a.click()
      URL.revokeObjectURL(url)
      toast.sucesso('Arquivo gerado. Envie para a paciente por um canal seguro.')
      if (acessos) carregarAcessos()
    } catch (e) {
      toast.erro(mensagemErro(e))
    } finally {
      setExportando(false)
    }
  }

  const anonimizar = async () => {
    setAnonimizando(true)
    try {
      const r = await lgpdApi.anonimizar(paciente.id, motivo.trim())
      toast.sucesso(`Paciente anonimizada. ${r.data.midiasRemovidas} foto(s) removida(s).`)
      setModal(false)
      onAnonimizado()
    } catch (e) {
      toast.erro(mensagemErro(e))
    } finally {
      setAnonimizando(false)
    }
  }

  return (
    <Card>
      <div className="spread" style={{ marginBottom: 8 }}>
        <h3>Privacidade (LGPD)</h3>
        <div className="row">
          <button className="btn btn-soft btn-sm" onClick={carregarAcessos} disabled={carregandoAcessos}>
            {carregandoAcessos ? 'Carregando…' : 'Quem acessou'}
          </button>
          <button className="btn btn-soft btn-sm" onClick={exportar} disabled={exportando || jaAnonimizado}>
            {exportando ? 'Gerando…' : 'Exportar dados'}
          </button>
          <button className="btn btn-danger btn-sm" onClick={() => { setMotivo(''); setConfirmacao(''); setModal(true) }} disabled={jaAnonimizado}>
            Anonimizar
          </button>
        </div>
      </div>
      <p className="muted" style={{ fontSize: 13, margin: 0 }}>
        Use quando a paciente pedir uma cópia dos dados dela ou a exclusão. Toda ação aqui fica registrada.
      </p>

      {acessos && (
        <div className="table-wrap" style={{ marginTop: 12 }}>
          {acessos.length === 0 ? (
            <EmptyState titulo="Nenhum acesso registrado ainda" />
          ) : (
            <table className="data">
              <thead><tr><th>Quando</th><th>Quem</th><th>O quê</th><th>Onde</th></tr></thead>
              <tbody>
                {acessos.map((a, i) => (
                  <tr key={i}>
                    <td>{formatarDataHora(a.dataHora)}</td>
                    <td>{a.usuario ?? '—'}</td>
                    <td>{ROTULO_ACAO[a.acao] ?? a.acao}</td>
                    <td>{a.detalhe ?? '—'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      )}

      <Modal aberto={modal} titulo="Anonimizar paciente" onFechar={() => setModal(false)}>
        <div className="alert alert-err">
          Isto <strong>não pode ser desfeito</strong>. Nome, CPF, telefone, endereço e as fotos de{' '}
          <strong>{paciente.nome}</strong> serão apagados. O histórico de atendimentos fica, sem identificar a paciente.
        </div>
        <p className="muted" style={{ fontSize: 13 }}>Se a paciente quiser uma cópia, exporte os dados antes.</p>
        <Field label="Motivo">
          <textarea value={motivo} onChange={(e) => setMotivo(e.target.value)} placeholder="Ex.: pedido da paciente por WhatsApp em 07/12" />
        </Field>
        <Field label="Digite ANONIMIZAR para confirmar">
          <input value={confirmacao} onChange={(e) => setConfirmacao(e.target.value)} />
        </Field>
        <div className="row" style={{ marginTop: 16, justifyContent: 'flex-end' }}>
          <button className="btn btn-ghost" onClick={() => setModal(false)}>Cancelar</button>
          <button
            className="btn btn-danger"
            onClick={anonimizar}
            disabled={anonimizando || confirmacao.trim().toUpperCase() !== 'ANONIMIZAR' || !motivo.trim()}
          >
            {anonimizando ? 'Anonimizando…' : 'Anonimizar definitivamente'}
          </button>
        </div>
      </Modal>
    </Card>
  )
}
