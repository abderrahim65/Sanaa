import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ProductDetail,
  ProductSummary,
  SearchRequest,
  SearchResponse,
} from '../models/product';

export interface CreateProductRequest {
  name: string;
  category: string;
  shortDescription: string;
  description: string;
  widthCm: number;
  depthCm: number;
  heightCm: number;
  material: string;
  finish: string;
  posterUrl?: string | null;
  modelUrl?: string | null;
  isPublished: boolean;
}

export interface ProductPage {
  items: ProductSummary[];
  total: number;
  page: number;
  pageSize: number;
}

@Injectable({ providedIn: 'root' })
export class ProductsApiService {
  private readonly http = inject(HttpClient);
  private readonly productsUrl = '/api/products';

  getProducts(): Observable<ProductPage> {
    return this.http.get<ProductPage>(this.productsUrl);
  }

  getProduct(id: string): Observable<ProductDetail> {
    return this.http.get<ProductDetail>(`${this.productsUrl}/${encodeURIComponent(id)}`);
  }

  createProduct(request: CreateProductRequest): Observable<ProductDetail> {
    return this.http.post<ProductDetail>(this.productsUrl, request, { withCredentials: true });
  }

  search(request: SearchRequest): Observable<SearchResponse> {
    return this.http.post<SearchResponse>('/api/search', request);
  }

  submitFeedback(searchId: string, isUseful: boolean): Observable<void> {
    return this.http.post<void>(
      '/api/search-feedback',
      { searchId, isUseful },
      { withCredentials: true },
    );
  }
}
