const STUDENTS = Object.freeze([
    Object.freeze({
        name: 'Leonel Alejandro Toloza',
        email: 'Leonel.Toloza0125@jala.university',
        code: 'STU-953.ARG-C5',
    }),
    Object.freeze({
        name: 'Luis Barajas Cabrera',
        email: 'Luis.Barajas0125@jala.university',
        code: 'STU-1112.COL.C5',
    }),
    Object.freeze({
        name: 'Alejandra Valenzuela',
        email: 'Alejandra.Valenzuela0125@jala.university',
        code: 'STU-1056.BO.C5',
    }),
    Object.freeze({
        name: 'Joel Luna',
        email: 'Joel.Luna0125@jala.university',
        code: 'STU-1039.ARG.C5',
    }),
]);

const INSTRUCTORS = Object.freeze([
    Object.freeze({
        name: 'Jair Alarcon',
        email: 'Jair.Alarcon@jala.university',
        role: 'Masterclass',
    }),
    Object.freeze({
        name: 'Juan Esteves Giratá',
        email: 'Juan.Esteves@jala.university',
        role: 'Practitioner',
    }),
]);

export class FooterViewModel {
    #listeners = new Set();

    get brand() {
        return 'Qatu';
    }

    get projectDescription() {
        return 'Capstone project · Jala University';
    }

    get courseName() {
        return 'Software Development 4';
    }

    get courseCode() {
        return 'CSSD-245 · Official - ES';
    }

    get students() {
        return STUDENTS;
    }

    get instructors() {
        return INSTRUCTORS;
    }

    subscribe(listener) {
        this.#listeners.add(listener);
        listener();
        return () => this.#listeners.delete(listener);
    }
}
