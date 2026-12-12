ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0.xy
dcl_input_ps linear v0.z
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 3
mad r0.xy, v0.xy, l(2, 2, 0, 0), l(-1, -1, 0, 0)
mul r0.zw, r0.xy, l(0, 0, 1.44269502, 1.44269502)
exp r1.xy, r0.zw
exp r0.zw, -r0.zw
add r0.z, r0.z, r1.x
add r0.w, -r0.w, r1.y
mad r0.z, r0.z, l(0.5), l(-1)
mul r0.z, r0.z, r0.w
mul r0.w, v0.y, cb0[0].x
sincos r1.x, r2.x, r0.w
div r0.w, r1.x, r2.x
mul r0.xy, r0.ww, r0.xy
mul r0.x, r0.y, r0.x
mad o0.w, r0.z, l(0.5), r0.x
mul r0.xyz, v1.xyz, cb0[0].yyy
mul r0.xyz, r0.xyz, l(1.44269502, 1.44269502, 1.44269502, 0)
exp r1.xyz, r0.xyz
exp r0.xyz, -r0.xyz
add r2.xyz, r0.xyz, r1.xyz
add r0.xyz, -r0.xyz, r1.xyz
div r1.xyz, l(1, 1, 1, 1), r2.xyz
mul r0.xyz, r0.xyz, r1.xyz
mul r0.w, -v0.z, cb0[0].z
mul r0.w, r0.w, l(1.44269502)
exp r0.w, r0.w
mul o0.xyz, r0.www, r0.xyz
ret
