/**
 * Ambiente de demonstração (deploy/docker-compose.demo.yml): o mesmo build do SPA é servido
 * na produção e na demo, então a distinção é feita pelo endereço — a demo roda num
 * subdomínio que começa com "demo." (ex.: demo.suaclinica.com.br).
 */
export const ehDemo = window.location.hostname.startsWith('demo.')

/** Mostrar atalhos de login com as contas públicas: só na demo e no `npm run dev`. */
export const mostrarContasDemo = ehDemo || import.meta.env.DEV

export const CONTAS_DEMO = [
  { papel: 'Admin', email: 'admin@clinica.local', descricao: 'vê tudo, gerencia equipe' },
  { papel: 'Recepção', email: 'recepcao@clinica.local', descricao: 'triagem e agenda' },
  { papel: 'Profissional', email: 'profissional@clinica.local', descricao: 'atendimentos e mídia' },
] as const

export const SENHA_DEMO = 'Admin@123'
