ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texturecube (float,float,float,float) t0
dcl_input_ps linear v0.xyz
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 5
div r0.x, l(1, 1, 1, 1), cb0[0].w
mul r0.y, r0.x, r0.x
add r1.xyz, v0.xyz, -cb0[0].xyz
dp3 r0.z, r1.xyz, r1.xyz
rsq r0.z, r0.z
mul r1.xyz, r0.zzz, r1.xyz
dp3 r0.z, v1.xyz, v1.xyz
rsq r0.z, r0.z
mul r2.xyz, r0.zzz, v1.xyz
dp3 r0.z, r1.xyz, r2.xyz
mad r0.w, -r0.z, r0.z, l(1)
mad r0.y, -r0.y, r0.w, l(1)
mad r0.w, -r0.w, l(0.5625), l(1)
sqrt r1.w, r0.y
ge r0.y, r0.y, l(0)
mad r1.w, r0.x, r0.z, r1.w
mul r3.xyz, r2.xyz, r1.www
mad r3.xyz, r0.xxx, r1.xyz, -r3.xyz
and r3.xyz, r0.yyy, r3.xyz
sample r3, r3.xyzx, t0, s0
sqrt r0.x, r0.w
ge r0.y, r0.w, l(0)
mad r0.x, r0.z, l(0.75), r0.x
add r0.z, r0.z, r0.z
mad r4.xyz, r2.xyz, -r0.zzz, r1.xyz
sample r4, r4.xyzx, t0, s0
mul r0.xzw, r2.xyz, r0.xxx
dp3_sat r1.w, -r1.xyz, r2.xyz
mad r0.xzw, r1.xyz, l(0.75, 0, 0.75, 0.75), -r0.xzw
and r0.xyz, r0.xzw, r0.yyy
sample r0, r0.xyzx, t0, s0
mul r0.xyz, r0.xyz, l(0.5, 0.5, 0.5, 0)
mad r0.xyz, r3.xyz, l(0.5, 0.5, 0.5, 0), r0.xyz
add r0.w, -r1.w, l(1)
add r1.xyz, -r0.xyz, r4.xyz
mul r1.w, r0.w, r0.w
mul r1.w, r1.w, r1.w
mul r0.w, r0.w, r1.w
mad o0.xyz, r0.www, r1.xyz, r0.xyz
mov o0.w, l(1)
ret
