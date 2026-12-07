import { api } from './client'
import type {
  AcessoPacienteDto,
  AnonimizacaoResultado,
  AberturaLinkDto,
  AgendamentoDto,
  AnamneseDetalhe,
  AtualizarProcedimentoRequest,
  CriarAnamneseManualRequest,
  CriarAgendamentoRequest,
  CriarPacienteRequest,
  CriarProcedimentoRequest,
  DecisaoResultado,
  DuplicidadeResponse,
  IntakeResultado,
  LinkGeradoDto,
  LinkPublicoDto,
  RelatorioOrigensDto,
  MidiaDto,
  PacienteDto,
  PacienteListItem,
  AtualizarUsuarioRequest,
  CriarUsuarioRequest,
  EquipeUsuario,
  LimiteProfissionaisDto,
  ProcedimentoDto,
  ProfissionalListItem,
  SolicitacaoDetalhe,
  SolicitacaoListItem,
  StatusAgendamento,
  StatusSolicitacao,
  UsuarioLogado,
} from './types'

// ---- Auth / Usuários ----
export const authApi = {
  login: (email: string, senha: string) =>
    api.post<{ token: string; expiraEm: string; usuario: UsuarioLogado }>('/api/auth/login', { email, senha }),
  me: () => api.get<UsuarioLogado>('/api/auth/me'),
}

export const usuariosApi = {
  profissionais: () => api.get<ProfissionalListItem[]>('/api/usuarios/profissionais'),
  trocarMinhaSenha: (senhaAtual: string, novaSenha: string) =>
    api.put('/api/usuarios/me/senha', { senhaAtual, novaSenha }),
  // Gestão de equipe (Admin/SuperAdmin)
  listar: (incluirInativos = false) =>
    api.get<EquipeUsuario[]>('/api/usuarios', { params: { incluirInativos } }),
  criar: (req: CriarUsuarioRequest) => api.post<EquipeUsuario>('/api/usuarios', req),
  atualizar: (id: string, req: AtualizarUsuarioRequest) =>
    api.put<EquipeUsuario>(`/api/usuarios/${id}`, req),
  desativar: (id: string) => api.delete(`/api/usuarios/${id}`),
  limiteProfissionais: () => api.get<LimiteProfissionaisDto>('/api/usuarios/limite-profissionais'),
}

// ---- Pacientes ----
export const pacientesApi = {
  buscar: (termo: string, page = 1, pageSize = 20) =>
    api.get<PacienteListItem[]>('/api/pacientes', { params: { termo: termo || undefined, page, pageSize } }),
  obter: (id: string) => api.get<PacienteDto>(`/api/pacientes/${id}`),
  duplicidade: (cpf?: string, telefone?: string) =>
    api.get<DuplicidadeResponse>('/api/pacientes/duplicidade', {
      params: { cpf: cpf || undefined, telefone: telefone || undefined },
    }),
  criar: (req: CriarPacienteRequest) => api.post<PacienteDto>('/api/pacientes', req),
  atualizar: (id: string, req: CriarPacienteRequest) => api.put<PacienteDto>(`/api/pacientes/${id}`, req),
  anamneses: (id: string) => api.get<AnamneseDetalhe[]>(`/api/pacientes/${id}/anamneses`),
  criarAnamneseManual: (id: string, req: CriarAnamneseManualRequest) =>
    api.post<AnamneseDetalhe>(`/api/pacientes/${id}/anamneses`, req),
}

// ---- Procedimentos ----
export const procedimentosApi = {
  listar: (incluirInativos = false) =>
    api.get<ProcedimentoDto[]>('/api/procedimentos', { params: { incluirInativos } }),
  criar: (req: CriarProcedimentoRequest) => api.post<ProcedimentoDto>('/api/procedimentos', req),
  atualizar: (id: string, req: AtualizarProcedimentoRequest) =>
    api.put<ProcedimentoDto>(`/api/procedimentos/${id}`, req),
}

// ---- Anamnese (link interno) ----
export const anamneseApi = {
  gerarLink: (telefoneDestino?: string, validadeHoras = 48, pacienteId?: string) =>
    api.post<LinkGeradoDto>('/api/anamnese/links', {
      telefoneDestino: telefoneDestino || undefined, validadeHoras, pacienteId: pacienteId || undefined,
    }),
}

// ---- Intake público (sem login) ----
export const publicAnamneseApi = {
  abrir: (token: string) => api.get<AberturaLinkDto>(`/api/public/anamnese/${token}`),
  submeter: (token: string, payload: unknown) =>
    api.post<IntakeResultado>(`/api/public/anamnese/${token}`, payload),
}

// ---- Link fixo da clínica (sem login): bio do Instagram, QR code, anúncio ----
export const publicClinicaApi = {
  abrir: (codigo: string) => api.get<AberturaLinkDto>(`/api/public/clinica/${encodeURIComponent(codigo)}`),
  submeter: (codigo: string, origem: string, payload: unknown) =>
    api.post<IntakeResultado>(`/api/public/clinica/${encodeURIComponent(codigo)}`, payload, {
      params: { origem: origem || undefined },
    }),
}

export const clinicaApi = {
  linkPublico: () => api.get<LinkPublicoDto>('/api/clinica/link-publico'),
  configurarLinkPublico: (codigo: string, ativo: boolean) =>
    api.put<LinkPublicoDto>('/api/clinica/link-publico', { codigo, ativo }),
}

export const relatoriosApi = {
  origens: (de?: string, ate?: string) => api.get<RelatorioOrigensDto>('/api/relatorios/origens', { params: { de, ate } }),
}

// ---- Triagem ----
export const triagemApi = {
  fila: (status?: StatusSolicitacao) =>
    api.get<SolicitacaoListItem[]>('/api/triagem', { params: { status } }),
  detalhe: (id: string) => api.get<SolicitacaoDetalhe>(`/api/triagem/${id}`),
  assumir: (id: string) => api.post(`/api/triagem/${id}/assumir`),
  agendar: (id: string, req: {
    usuarioProfissionalId: string
    procedimentoId?: string | null
    inicio: string
    valorCobrado?: number | null
    observacao?: string | null
  }) => api.post<DecisaoResultado>(`/api/triagem/${id}/agendar`, req),
  recusar: (id: string, motivo: string) =>
    api.post<DecisaoResultado>(`/api/triagem/${id}/recusar`, { motivo }),
}

// ---- Agenda ----
export const agendaApi = {
  listar: (profissionalId?: string, de?: string, ate?: string) =>
    api.get<AgendamentoDto[]>('/api/agenda', {
      params: { profissionalId: profissionalId || undefined, de, ate },
    }),
  criar: (req: CriarAgendamentoRequest) => api.post<AgendamentoDto>('/api/agenda', req),
  alterarStatus: (id: string, status: StatusAgendamento, motivoCancelamento?: string) =>
    api.patch(`/api/agenda/${id}/status`, { status, motivoCancelamento: motivoCancelamento || undefined }),
  atualizarValor: (id: string, valorCobrado: number) =>
    api.patch(`/api/agenda/${id}/valor`, { valorCobrado }),
}

// ---- Mídia ----
export const midiasApi = {
  listar: (pacienteId: string) => api.get<MidiaDto[]>('/api/midias', { params: { pacienteId } }),
  upload: (form: FormData) =>
    api.post<MidiaDto>('/api/midias', form, { headers: { 'Content-Type': 'multipart/form-data' } }),
  conteudo: (id: string) => api.get<Blob>(`/api/midias/${id}/conteudo`, { responseType: 'blob' }),
  renomear: (id: string, nomeArquivo: string) => api.patch<MidiaDto>(`/api/midias/${id}`, { nomeArquivo }),
  remover: (id: string) => api.delete(`/api/midias/${id}`),
}

// ---- LGPD (Admin) ----
export const lgpdApi = {
  acessos: (pacienteId: string) => api.get<AcessoPacienteDto[]>(`/api/lgpd/pacientes/${pacienteId}/acessos`),
  exportar: (pacienteId: string) => api.get<unknown>(`/api/lgpd/pacientes/${pacienteId}/exportar`),
  anonimizar: (pacienteId: string, motivo: string) =>
    api.post<AnonimizacaoResultado>(`/api/lgpd/pacientes/${pacienteId}/anonimizar`, { motivo }),
}
