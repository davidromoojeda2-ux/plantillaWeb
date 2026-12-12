/** Páginas reales, importadas como texto por las pruebas. */
declare module '*.html?raw' {
  const html: string;
  export default html;
}

/** Scripts de wwwroot que aún no son módulos, importados como texto por las pruebas. */
declare module '*.js?raw' {
  const script: string;
  export default script;
}
