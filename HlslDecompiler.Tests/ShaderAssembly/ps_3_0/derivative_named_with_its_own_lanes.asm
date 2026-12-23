ps_3_0
dcl_texcoord v0.xy
dcl_texcoord1 v1.xy
dcl_2d s0
dsx r0.xy, v1.xy
add r0.zw, r0.xy, r0.xy
dsy r1.xy, v1.xy
add r1.zw, r1.xy, r1.xy
texldd r2, v0.xy, s0, r0.zw, r1.zw
add r0.zw, v0.xy, v0.xy
texldd r0, r0.zw, s0, r0.xy, r1.xy
add oC0, r0, r2
