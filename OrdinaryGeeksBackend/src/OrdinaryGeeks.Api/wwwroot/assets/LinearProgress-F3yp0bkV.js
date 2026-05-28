import{A as e,D as t,Kt as n,M as r,O as i,Q as a,Qt as o,R as s,St as c,V as l,ct as u,et as d,kt as f,ot as p,p as m,st as h,xt as g}from"./index-Dn0YlOBN.js";var _=o(n());function v(e){return h(`MuiLinearProgress`,e)}p(`MuiLinearProgress`,[`root`,`colorPrimary`,`colorSecondary`,`determinate`,`indeterminate`,`buffer`,`query`,`dashed`,`dashedColorPrimary`,`dashedColorSecondary`,`bar`,`bar1`,`bar2`,`barColorPrimary`,`barColorSecondary`,`bar1Indeterminate`,`bar1Determinate`,`bar1Buffer`,`bar2Indeterminate`,`bar2Buffer`]);var y=f(),b=4,x=c`
  0% {
    left: -35%;
    right: 100%;
  }

  60% {
    left: 100%;
    right: -90%;
  }

  100% {
    left: 100%;
    right: -90%;
  }
`,S=typeof x==`string`?null:g`
        animation: ${x} 2.1s cubic-bezier(0.65, 0.815, 0.735, 0.395) infinite;
      `,C=c`
  0% {
    left: -200%;
    right: 100%;
  }

  60% {
    left: 107%;
    right: -8%;
  }

  100% {
    left: 107%;
    right: -8%;
  }
`,w=typeof C==`string`?null:g`
        animation: ${C} 2.1s cubic-bezier(0.165, 0.84, 0.44, 1) 1.15s infinite;
      `,T=c`
  0% {
    opacity: 1;
    background-position: 0 -23px;
  }

  60% {
    opacity: 0;
    background-position: 0 -23px;
  }

  100% {
    opacity: 1;
    background-position: -200px -23px;
  }
`,E=typeof T==`string`?null:g`
        animation: ${T} 3s infinite linear;
      `,D=t=>{let{classes:n,variant:r,color:i}=t;return l({root:[`root`,`color${e(i)}`,r],dashed:[`dashed`,`dashedColor${e(i)}`],bar1:[`bar`,`bar1`,`barColor${e(i)}`,(r===`indeterminate`||r===`query`)&&`bar1Indeterminate`,r===`determinate`&&`bar1Determinate`,r===`buffer`&&`bar1Buffer`],bar2:[`bar`,`bar2`,r!==`buffer`&&`barColor${e(i)}`,r===`buffer`&&`color${e(i)}`,(r===`indeterminate`||r===`query`)&&`bar2Indeterminate`,r===`buffer`&&`bar2Buffer`]},v,n)},O=(e,t)=>e.vars?e.vars.palette.LinearProgress[`${t}Bg`]:e.palette.mode===`light`?d(e.palette[t].main,.62):a(e.palette[t].main,.5),k=r(`span`,{name:`MuiLinearProgress`,slot:`Root`,overridesResolver:(t,n)=>{let{ownerState:r}=t;return[n.root,n[`color${e(r.color)}`],n[r.variant]]}})(i(({theme:e})=>({position:`relative`,overflow:`hidden`,display:`block`,height:4,zIndex:0,"@media print":{colorAdjust:`exact`},variants:[...Object.entries(e.palette).filter(m()).map(([t])=>({props:{color:t},style:{backgroundColor:O(e,t)}})),{props:({ownerState:e})=>e.color===`inherit`&&e.variant!==`buffer`,style:{"&::before":{content:`""`,position:`absolute`,left:0,top:0,right:0,bottom:0,backgroundColor:`currentColor`,opacity:.3}}},{props:{variant:`buffer`},style:{backgroundColor:`transparent`}},{props:{variant:`query`},style:{transform:`rotate(180deg)`}}]}))),A=r(`span`,{name:`MuiLinearProgress`,slot:`Dashed`,overridesResolver:(t,n)=>{let{ownerState:r}=t;return[n.dashed,n[`dashedColor${e(r.color)}`]]}})(i(({theme:e})=>({position:`absolute`,marginTop:0,height:`100%`,width:`100%`,backgroundSize:`10px 10px`,backgroundPosition:`0 -23px`,variants:[{props:{color:`inherit`},style:{opacity:.3,backgroundImage:`radial-gradient(currentColor 0%, currentColor 16%, transparent 42%)`}},...Object.entries(e.palette).filter(m()).map(([t])=>{let n=O(e,t);return{props:{color:t},style:{backgroundImage:`radial-gradient(${n} 0%, ${n} 16%, transparent 42%)`}}})]})),E||{animation:`${T} 3s infinite linear`}),j=r(`span`,{name:`MuiLinearProgress`,slot:`Bar1`,overridesResolver:(t,n)=>{let{ownerState:r}=t;return[n.bar,n.bar1,n[`barColor${e(r.color)}`],(r.variant===`indeterminate`||r.variant===`query`)&&n.bar1Indeterminate,r.variant===`determinate`&&n.bar1Determinate,r.variant===`buffer`&&n.bar1Buffer]}})(i(({theme:e})=>({width:`100%`,position:`absolute`,left:0,bottom:0,top:0,transition:`transform 0.2s linear`,transformOrigin:`left`,variants:[{props:{color:`inherit`},style:{backgroundColor:`currentColor`}},...Object.entries(e.palette).filter(m()).map(([t])=>({props:{color:t},style:{backgroundColor:(e.vars||e).palette[t].main}})),{props:{variant:`determinate`},style:{transition:`transform .${b}s linear`}},{props:{variant:`buffer`},style:{zIndex:1,transition:`transform .${b}s linear`}},{props:({ownerState:e})=>e.variant===`indeterminate`||e.variant===`query`,style:{width:`auto`}},{props:({ownerState:e})=>e.variant===`indeterminate`||e.variant===`query`,style:S||{animation:`${x} 2.1s cubic-bezier(0.65, 0.815, 0.735, 0.395) infinite`}}]}))),M=r(`span`,{name:`MuiLinearProgress`,slot:`Bar2`,overridesResolver:(t,n)=>{let{ownerState:r}=t;return[n.bar,n.bar2,n[`barColor${e(r.color)}`],(r.variant===`indeterminate`||r.variant===`query`)&&n.bar2Indeterminate,r.variant===`buffer`&&n.bar2Buffer]}})(i(({theme:e})=>({width:`100%`,position:`absolute`,left:0,bottom:0,top:0,transition:`transform 0.2s linear`,transformOrigin:`left`,variants:[...Object.entries(e.palette).filter(m()).map(([t])=>({props:{color:t},style:{"--LinearProgressBar2-barColor":(e.vars||e).palette[t].main}})),{props:({ownerState:e})=>e.variant!==`buffer`&&e.color!==`inherit`,style:{backgroundColor:`var(--LinearProgressBar2-barColor, currentColor)`}},{props:({ownerState:e})=>e.variant!==`buffer`&&e.color===`inherit`,style:{backgroundColor:`currentColor`}},{props:{color:`inherit`},style:{opacity:.3}},...Object.entries(e.palette).filter(m()).map(([t])=>({props:{color:t,variant:`buffer`},style:{backgroundColor:O(e,t),transition:`transform .${b}s linear`}})),{props:({ownerState:e})=>e.variant===`indeterminate`||e.variant===`query`,style:{width:`auto`}},{props:({ownerState:e})=>e.variant===`indeterminate`||e.variant===`query`,style:w||{animation:`${C} 2.1s cubic-bezier(0.165, 0.84, 0.44, 1) 1.15s infinite`}}]}))),N=_.forwardRef(function(e,n){let r=t({props:e,name:`MuiLinearProgress`}),{className:i,color:a=`primary`,value:o,valueBuffer:c,variant:l=`indeterminate`,...d}=r,f={...r,color:a,variant:l},p=D(f),m=s(),h={},g={bar1:{},bar2:{}};if((l===`determinate`||l===`buffer`)&&o!==void 0){h[`aria-valuenow`]=Math.round(o),h[`aria-valuemin`]=0,h[`aria-valuemax`]=100;let e=o-100;m&&(e=-e),g.bar1.transform=`translateX(${e}%)`}if(l===`buffer`&&c!==void 0){let e=(c||0)-100;m&&(e=-e),g.bar2.transform=`translateX(${e}%)`}return(0,y.jsxs)(k,{className:u(p.root,i),ownerState:f,role:`progressbar`,...h,ref:n,...d,children:[l===`buffer`?(0,y.jsx)(A,{className:p.dashed,ownerState:f}):null,(0,y.jsx)(j,{className:p.bar1,ownerState:f,style:g.bar1}),l===`determinate`?null:(0,y.jsx)(M,{className:p.bar2,ownerState:f,style:g.bar2})]})});export{N as t};