ps_4_0
dcl_constantbuffer CB0[4], immediateIndexed
dcl_input_ps linear v0.xyz
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 2
dp3 r0.x, v1.xyz, v1.xyz
rsq r0.x, r0.x
mad r0.xyz, v1.xyz, r0.xxx, cb0[3].yzw
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul r0.xyz, r0.www, r0.xyz
dp3 r0.w, v0.xyz, v0.xyz
rsq r0.w, r0.w
mul r1.xyz, r0.www, v0.xyz
dp3 r0.x, r1.xyz, r0.xyz
dp3 r0.y, r1.xyz, cb0[3].yzw
ge r0.zw, r0.xy, l(0, 0, 0, 0)
log r0.x, r0.x
mul r0.x, r0.x, cb0[3].x
exp r0.x, r0.x
max r0.y, r0.y, l(0)
mad r1, cb0[1], r0.y, cb0[0]
and r0.y, r0.w, r0.z
and r0.x, r0.x, r0.y
mad o0, cb0[2], r0.x, r1
ret
