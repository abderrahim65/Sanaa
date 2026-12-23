import { ProductCategory, ProductSummary } from './product';

export interface RequestSummary {
  id: string;
  reference: string;
  category: ProductCategory;
  status: string;
  createdAt: string;
  updatedAt: string;
  productName: string | null;
  clientName: string;
  quoteCount: number;
  orderStatus: string | null;
}

export interface RequestPage {
  items: RequestSummary[];
  total: number;
  page: number;
  pageSize: number;
}

export interface RequestMessage {
  id: string;
  body: string;
  authorName: string;
  authorRole: string;
  createdAt: string;
}

export interface RequestClient {
  id: string;
  displayName: string;
  email: string;
}

export interface QuoteLine {
  id: string;
  designation: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface Quote {
  id: string;
  number: string;
  version: number;
  status: string;
  totalAmount: number;
  currency: string;
  leadTimeDays: number;
  validUntil: string;
  createdAt: string;
  sentAt: string | null;
  acceptedAt: string | null;
  lines: QuoteLine[];
}

export interface OrderHistoryEntry {
  fromStatus: string | null;
  toStatus: string;
  authorName: string;
  changedAt: string;
  note: string | null;
}

export interface Order {
  id: string;
  reference: string;
  status: string;
  targetDate: string | null;
  createdAt: string;
  requestId: string;
  quoteNumber: string;
  totalAmount: number;
  history: OrderHistoryEntry[];
  allowedNextStatuses: string[];
}

export interface RequestDetail extends RequestSummary {
  widthCm: number;
  depthCm: number;
  heightCm: number;
  material: string;
  finish: string;
  quantity: number;
  description: string;
  desiredDate: string | null;
  product: ProductSummary | null;
  client: RequestClient;
  messages: RequestMessage[];
  quotes: Quote[];
  order: Order | null;
}

export interface RequestPageResult {
  items: RequestSummary[];
  total: number;
  page: number;
  pageSize: number;
}

export interface CreateRequest {
  category: ProductCategory;
  widthCm: number;
  depthCm: number;
  heightCm: number;
  material: string;
  finish: string;
  quantity: number;
  description: string;
  productId: string | null;
  desiredDate: string | null;
}

export interface CreateQuote {
  validUntil: string;
  leadTimeDays: number;
  lines: Array<{
    designation: string;
    quantity: number;
    unitPrice: number;
  }>;
}

export interface AcceptQuoteResponse {
  quote: Quote;
  order: Order;
}

export interface OrderPage {
  items: Order[];
  total: number;
  page: number;
  pageSize: number;
}

export interface UpdateOrderStatus {
  status: string;
  note: string | null;
}
