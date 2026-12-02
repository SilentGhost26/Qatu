import '../styles/components/footer.css';

export class FooterView {
    #root;
    #viewModel;
    #unsubscribe;

    constructor(root, viewModel) {
        if (!(root instanceof HTMLElement)) {
            throw new TypeError('FooterView requires a valid HTML mount element.');
        }

        this.#root = root;
        this.#viewModel = viewModel;
    }

    mount() {
        this.#unsubscribe = this.#viewModel.subscribe(() => this.#render());
    }

    destroy() {
        this.#unsubscribe?.();
        this.#unsubscribe = null;
        this.#root.replaceChildren();
    }

    #render() {
        this.#root.innerHTML = `
            <footer class="qatu-footer" aria-label="Academic team and course">
                <div class="qatu-footer__container">
                    <div class="qatu-footer__header">
                        <div>
                            <span class="qatu-footer__brand">${this.#viewModel.brand}</span>
                            <p class="qatu-footer__muted">${this.#viewModel.projectDescription}</p>
                        </div>
                        <div class="qatu-footer__course">
                            <p class="qatu-footer__course-name">${this.#viewModel.courseName}</p>
                            <p class="qatu-footer__muted">${this.#viewModel.courseCode}</p>
                        </div>
                    </div>

                    <section class="qatu-footer__section" aria-labelledby="footer-students-title">
                        <h2 class="qatu-footer__heading" id="footer-students-title">Students</h2>
                        <table class="qatu-footer__table" aria-labelledby="footer-students-title">
                            <thead>
                                <tr>
                                    <th scope="col">Name</th>
                                    <th scope="col">Institutional email</th>
                                    <th scope="col">Student ID</th>
                                </tr>
                            </thead>
                            <tbody>
                                ${this.#viewModel.students.map(student => this.#studentRow(student)).join('')}
                            </tbody>
                        </table>
                    </section>

                    <section class="qatu-footer__section" aria-labelledby="footer-instructors-title">
                        <h2 class="qatu-footer__heading" id="footer-instructors-title">Instructors</h2>
                        <table class="qatu-footer__table" aria-labelledby="footer-instructors-title">
                            <thead>
                                <tr>
                                    <th scope="col">Name</th>
                                    <th scope="col">Institutional email</th>
                                    <th scope="col">Role</th>
                                </tr>
                            </thead>
                            <tbody>
                                ${this.#viewModel.instructors.map(instructor => this.#instructorRow(instructor)).join('')}
                            </tbody>
                        </table>
                    </section>

                    <div class="qatu-footer__bottom">
                        <p>Academic project for ${this.#viewModel.courseName}.</p>
                        <span>Jala University</span>
                    </div>
                </div>
            </footer>
        `;
    }

    #studentRow(student) {
        const code = student.code
            ? student.code
            : '<span class="qatu-footer__empty-code" aria-label="To be completed"></span>';

        return `
            <tr>
                <th scope="row">${student.name}</th>
                <td><a href="mailto:${student.email}">${student.email}</a></td>
                <td><span class="qatu-footer__mobile-label">Student ID</span>${code}</td>
            </tr>
        `;
    }

    #instructorRow(instructor) {
        return `
            <tr>
                <th scope="row">${instructor.name}</th>
                <td><a href="mailto:${instructor.email}">${instructor.email}</a></td>
                <td><span class="qatu-footer__mobile-label">Role</span>${instructor.role}</td>
            </tr>
        `;
    }
}
