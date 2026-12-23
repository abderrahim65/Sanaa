import { Routes } from '@angular/router';
import { requireAdmin, requireAuth, requireClient, requireStaff } from './core/guards/auth.guard';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./features/home/home-page.component')
      .then((module) => module.HomePageComponent),
  },
  {
    path: 'catalogue',
    loadComponent: () => import('./features/catalogue/catalogue-page.component')
      .then((module) => module.CataloguePageComponent),
  },
  {
    path: 'produits/:id',
    loadComponent: () => import('./features/products/product-detail-page.component')
      .then((module) => module.ProductDetailPageComponent),
  },
  {
    path: 'connexion',
    loadComponent: () => import('./features/auth/login-page.component')
      .then((module) => module.LoginPageComponent),
  },
  {
    path: 'inscription',
    loadComponent: () => import('./features/auth/register-page.component')
      .then((module) => module.RegisterPageComponent),
  },
  {
    path: 'demandes/nouvelle',
    canActivate: [requireClient],
    loadComponent: () => import('./features/requests/new-request-page.component')
      .then((module) => module.NewRequestPageComponent),
  },
  {
    path: 'espace',
    canActivate: [requireClient],
    loadComponent: () => import('./features/requests/request-list-page.component')
      .then((module) => module.RequestListPageComponent),
  },
  {
    path: 'demandes/:id',
    canActivate: [requireAuth],
    loadComponent: () => import('./features/requests/request-detail-page.component')
      .then((module) => module.RequestDetailPageComponent),
  },
  {
    path: 'commandes/:id',
    canActivate: [requireAuth],
    loadComponent: () => import('./features/orders/order-detail-page.component')
      .then((module) => module.OrderDetailPageComponent),
  },
  {
    path: 'atelier',
    canActivate: [requireStaff],
    loadComponent: () => import('./features/workshop/workshop-page.component')
      .then((module) => module.WorkshopPageComponent),
  },
  {
    path: 'admin',
    canActivate: [requireAdmin],
    loadComponent: () => import('./features/admin/admin-page.component')
      .then((module) => module.AdminPageComponent),
  },
  { path: '**', redirectTo: 'catalogue' },
];
