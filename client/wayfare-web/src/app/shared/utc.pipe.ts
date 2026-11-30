import { Pipe, PipeTransform } from '@angular/core';
import { asUtc } from './format';

/** Use before `date`:  {{ step.dueAt | utc | date: 'd MMM y, HH:mm' }} */
@Pipe({ name: 'utc' })
export class UtcPipe implements PipeTransform {
  transform(value: string | null | undefined): string | null {
    return asUtc(value);
  }
}