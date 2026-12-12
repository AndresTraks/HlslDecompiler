ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_input_ps linear v0.xyz
dcl_input_ps linear v1
dcl_input_ps linear v2.xy
dcl_output o0
dcl_temps 2
max r0.xyz, v0.xyz, l(0, 0, 0, 0)
dp3 r0.w, r0.xyz, r0.xyz
ne r0.w, r0.w, l(0)
mul r1.xyz, v1.xyz, cb0[0].xyz
mul r0.xyz, r0.xyz, r1.xyz
movc r0.xyz, r0.www, r0.xyz, r1.xyz
max r1.xy, v2.xy, l(0, 0, 0, 0)
dp2 r0.w, r1.xy, r1.xy
ne r0.w, r0.w, l(0)
movc r0.w, r0.w, l(1), l(0.5)
mul o0.xyz, r0.www, r0.xyz
mov_sat r0.xyz, v1.xyz
mul r0.x, r0.y, r0.x
mul r0.x, r0.z, r0.x
ne r0.x, r0.x, l(0)
and o0.w, r0.x, v1.w
ret
