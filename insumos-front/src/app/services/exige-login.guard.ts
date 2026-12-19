import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const exigeLogin: CanActivateFn = () =>
  inject(AuthService).token() ? true : inject(Router).createUrlTree(['/entrar']);
