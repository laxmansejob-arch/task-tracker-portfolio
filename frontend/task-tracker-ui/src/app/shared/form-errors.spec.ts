import { FormControl, FormGroup, Validators } from '@angular/forms';
import { collectErrors, errorMessage } from './form-errors';

describe('form error messages', () => {
  it('produces readable messages per error type', () => {
    expect(errorMessage({ required: true }, 'Title')).toBe('Title is required.');
    expect(errorMessage({ maxlength: { requiredLength: 100 } }, 'Name')).toBe('Name must be 100 characters or fewer.');
    expect(errorMessage({ server: 'From API.' }, 'Name')).toBe('From API.');
    expect(errorMessage(null, 'Name')).toBe('');
  });

  it('collects errors in field order with the input id to link to', () => {
    const form = new FormGroup({
      name: new FormControl('', Validators.required),
      description: new FormControl('ok'),
    });
    expect(collectErrors(form, { name: ['project-name', 'Name'], description: ['d', 'Description'] }))
      .toEqual([{ fieldId: 'project-name', message: 'Name is required.' }]);
  });
});
