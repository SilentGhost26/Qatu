import { HeaderView } from './headerView.js';
import { HeaderViewModel } from '../viewmodels/headerViewModel.js';
import { FooterView } from './footerView.js';
import { FooterViewModel } from '../viewmodels/footerViewModel.js';
import { showNotImplemented } from './notification.js';
import navigate from '../routes/router.js';

/**
 * Mounts the shared MVVM header and footer on either application page.
 */
export function mountSharedViews() {
    const headerViewModel = new HeaderViewModel(navigate, showNotImplemented);
    const headerView = new HeaderView(document.querySelector('#header-root'), headerViewModel);
    const footerViewModel = new FooterViewModel();
    const footerView = new FooterView(document.querySelector('#footer-root'), footerViewModel);

    headerView.mount();
    footerView.mount();
}
