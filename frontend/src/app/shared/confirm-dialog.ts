import { Component, ElementRef, afterNextRender, input, output, viewChild } from '@angular/core';

/**
 * A modal confirmation built on the native <dialog> element, which provides the focus trap,
 * the backdrop and closing with Escape. Render it only while a decision is pending.
 */
@Component({
  selector: 'app-confirm-dialog',
  templateUrl: './confirm-dialog.html',
  styleUrl: './confirm-dialog.css',
})
export class ConfirmDialog {
  readonly heading = input.required<string>();
  readonly message = input('');
  readonly confirmLabel = input('Confirm');
  readonly dismissLabel = input('Cancel');

  readonly confirmed = output<void>();
  readonly dismissed = output<void>();

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    afterNextRender(() => this.dialog().nativeElement.showModal());
  }

  /** A click that lands on the dialog element itself is a click on the backdrop. */
  protected dismissOnBackdropClick(event: MouseEvent): void {
    if (event.target === this.dialog().nativeElement) {
      this.dismissed.emit();
    }
  }
}
