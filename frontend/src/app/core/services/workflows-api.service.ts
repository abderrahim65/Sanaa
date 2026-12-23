import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AcceptQuoteResponse,
  CreateQuote,
  CreateRequest,
  Order,
  OrderPage,
  RequestDetail,
  RequestPageResult,
  RequestMessage,
  RequestSummary,
  UpdateOrderStatus,
} from '../models/workflows';

@Injectable({ providedIn: 'root' })
export class WorkflowsApiService {
  private readonly http = inject(HttpClient);

  getRequests(page = 1, pageSize = 20): Observable<RequestPageResult> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<RequestPageResult>('/api/requests', {
      params,
      withCredentials: true,
    });
  }

  getRequest(id: string): Observable<RequestDetail> {
    return this.http.get<RequestDetail>(`/api/requests/${encodeURIComponent(id)}`, {
      withCredentials: true,
    });
  }

  createRequest(request: CreateRequest): Observable<RequestSummary> {
    return this.http.post<RequestSummary>('/api/requests', request, {
      withCredentials: true,
    });
  }

  addMessage(requestId: string, body: string): Observable<RequestMessage> {
    return this.http.post<RequestMessage>(
      `/api/requests/${encodeURIComponent(requestId)}/messages`,
      { body },
      { withCredentials: true },
    );
  }

  createQuote(requestId: string, quote: CreateQuote): Observable<unknown> {
    return this.http.post(
      `/api/requests/${encodeURIComponent(requestId)}/quotes`,
      quote,
      { withCredentials: true },
    );
  }

  acceptQuote(quoteId: string): Observable<AcceptQuoteResponse> {
    return this.http.post<AcceptQuoteResponse>(
      `/api/quotes/${encodeURIComponent(quoteId)}/accept`,
      {},
      { withCredentials: true },
    );
  }

  getOrders(page = 1, pageSize = 20): Observable<OrderPage> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<OrderPage>('/api/orders', {
      params,
      withCredentials: true,
    });
  }

  getOrder(id: string): Observable<Order> {
    return this.http.get<Order>(`/api/orders/${encodeURIComponent(id)}`, {
      withCredentials: true,
    });
  }

  updateOrderStatus(
    id: string,
    update: UpdateOrderStatus,
  ): Observable<Order> {
    return this.http.patch<Order>(
      `/api/orders/${encodeURIComponent(id)}/status`,
      update,
      { withCredentials: true },
    );
  }
}
