export function Icon({name,size=22}:{name:string;size?:number}){
  const paths:Record<string,string>={
    shiny:'M12 2v5m0 10v5M2 12h5m10 0h5M8 12l4-5 4 5-4 5z',
    food:'M5 8h14v5l-3 5H8l-3-5zM9 4v1m6-1v1M3 8h18',
    pet:'M7 12V7h3v4-6h3v6-4h3v6-3h3v7l-4 5H9l-5-5v-4h3',
    camera:'M3 7h5l2-3h4l2 3h5v13H3zM8 10h8v7H8z',
    sound:'M4 9h4l5-4v14l-5-4H4zM17 8v8m3-11v14',
    mute:'M4 9h4l5-4v14l-5-4H4zM17 9l5 6m0-6-5 6',
    settings:'M9 3h6v4h5v5h-3v3h3v5h-5v2H9v-2H4v-5h3v-3H4V7h5zM10 10h4v5h-4z',
    box:'M3 8h18v12H3zM2 4h20v4H2zM9 12h6',
    bird:'M5 13V8l3-3h7l3 3v3h4l-4 3v4H6l-3-3H1v-4zM10 18v4m5-4v4M14 9h1',
    plus:'M12 4v16M4 12h16',close:'M5 5l14 14M19 5 5 19',
    arrow:'M5 12h14m-6-6 6 6-6 6',moon:'M15 3H9L4 8v8l5 5h8l4-5h-8l-4-5V5z',
    sun:'M8 8h8v8H8zM12 1v4m0 14v4M1 12h4m14 0h4M4 4l3 3m10 10 3 3M20 4l-3 3M7 17l-3 3',
    check:'M4 12l5 5L20 6',back:'M19 12H5m6-6-6 6 6 6',
    leaf:'M4 20V9l5-5h11v10l-5 5H5m0 0L16 8',hide:'M3 10l4-4h10l4 4v4l-4 4H7l-4-4zM3 21 21 3',
    book:'M3 4h8l1 3 1-3h8v16h-8l-1 2-1-2H3zM12 7v13'
  };
  return <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="square" strokeLinejoin="miter" aria-hidden="true"><path d={paths[name]||paths.bird}/></svg>
}
