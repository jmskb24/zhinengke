/**
 * 云小助客服工作台的跨端领域模型。
 *
 * WPF 当前使用同构的 C# record；这些 TypeScript 类型用于后续拆分 Web/Electron
 * 渲染层时保持消息、订单、工单和 Agent 状态的接口一致。
 */

export type Channel = '千牛' | '电话' | '网页' | '其他';
export type ConversationStatus = '待回复' | 'AI 已处理' | '人工接管';
export type AgentMode = 'ai' | 'human' | 'paused' | 'offline';
export type RiskLevel = 'low' | 'medium' | 'high';
export type TicketStatus = 'open' | 'processing' | 'resolved' | 'closed';
export type ServiceMode = 'full_auto' | 'semi_auto_ticket' | 'human_handoff';

export interface Message {
  id: string;
  conversationId: string;
  sender: 'customer' | 'agent' | 'ai' | 'system';
  content: string;
  createdAt: string;
  channel: Channel;
  knowledgeHits?: KnowledgeCitation[];
  attachments?: Attachment[];
}

export interface Attachment {
  id: string;
  name: string;
  url?: string;
  mimeType: string;
  size?: number;
}

export interface KnowledgeCitation {
  id: string;
  source: string;
  title: string;
  score: number;
}

export interface Order {
  id: string;
  customerId: string;
  productName: string;
  amount: number;
  quantity: number;
  status: '待发货' | '运输中' | '已签收' | '售后中' | '已完成';
  logistics?: string;
  createdAt: string;
}

export interface Ticket {
  id: string;
  conversationId: string;
  orderId?: string;
  type: '售后' | '投诉' | '退款' | '其他';
  status: TicketStatus;
  summary: string;
  assignee?: string;
  queue?: string;
  serviceMode?: ServiceMode;
  evidenceRequired?: boolean;
  customerVisible?: {
    ticketNumber: string;
    nextStep: string;
    returnGuidance?: string;
  };
  createdAt: string;
  updatedAt: string;
}

export interface CallRecord {
  id: string;
  conversationId: string;
  direction: 'inbound' | 'outbound';
  status: 'ringing' | 'connected' | 'ended' | 'failed';
  startedAt: string;
  endedAt?: string;
  recordingUrl?: string;
  transcript?: string;
  surveyId?: string;
}

export interface SatisfactionSurvey {
  id: string;
  conversationId: string;
  customerId: string;
  source: 'conversation' | 'call' | 'ticket' | 'workflow';
  status: 'pending' | 'completed';
  rating?: number;
  comment?: string;
  createdAt: string;
  answeredAt?: string;
}

export interface ServiceModePolicy {
  id: ServiceMode;
  name: string;
  description: string;
}

export interface ServiceReport {
  serviceMode: ServiceMode;
  ticketTotal: number;
  ticketOpen: number;
  ticketUrgent: number;
  callTotal: number;
  surveyTotal: number;
  surveyAnswered: number;
  csat: number;
  aiAutoResolutionRate: number;
  healthScore: number;
}

export interface AgentStatus {
  mode: AgentMode;
  runtimeName: string;
  runtimeVersion: string;
  connected: boolean;
  targetAgent?: string;
  riskLevel: RiskLevel;
  lastTraceId?: string;
  message?: string;
  serviceMode?: ServiceMode;
}

export interface AiSuggestion {
  id: string;
  conversationId: string;
  text: string;
  confidence: number;
  citations: KnowledgeCitation[];
  createdAt: string;
  risk: RiskLevel;
}

export interface RiskCheck {
  level: RiskLevel;
  safe: boolean;
  summary: string;
  flags: Array<'price_promise' | 'after_sales_promise' | 'sensitive_content' | 'high_value_order' | 'missing_evidence'>;
  checkedAt: string;
}

export interface Conversation {
  id: string;
  customerId: string;
  customerName: string;
  initial: string;
  channel: Channel;
  status: ConversationStatus;
  preview: string;
  lastMessageAt: string;
  messages: Message[];
  orders: Order[];
  tickets: Ticket[];
  agent: AgentStatus;
  suggestion?: AiSuggestion;
  risk?: RiskCheck;
}

export type TopLevelTab = '服务台' | '订单中心' | '工单中心' | '智能助手' | '云呼叫';

