# Frontend

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 22.2.7.

## Development server

Use a Node.js release supported by the installed Angular CLI. Start the API and private AI
service in separate terminals, then start the frontend:

```bash
dotnet run --project SANAA.Api --no-launch-profile --urls http://localhost:5080
```

```bash
cd ai-service && uvicorn main:app --host 127.0.0.1 --port 8000
```

```bash
cd frontend && npm start
```

The Angular development server proxies `/api` requests to the local .NET API. Open
`http://localhost:4200/`; the application reloads when source files change.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
