ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xyz
dcl_input_ps linear v2.xyz
dcl_output o0
dcl_temps 3
mov r0.w, l(1)
mov r0.xyz, v1.xyz
mov r1.x, l(0)
loop
uge r1.y, r1.x, cb0[4].y
breakc_nz r1.y
mad r0.xyz, v2.xyz, cb0[4].xxx, r0.xyz
dp4 r2.x, r0, cb0[0]
dp4 r2.y, r0, cb0[1]
dp4 r1.y, r0, cb0[2]
dp4 r1.z, r0, cb0[3]
div r2.xy, r2.xy, r1.zz
div r1.y, r1.y, r1.z
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r2.x, t0.x, s0, l(0)
lt r1.y, r1.z, r1.y
if_nz r1.y
mov o0.xy, r2.xy
mov o0.zw, l(0, 0, 0, 1)
ret
endif
iadd r1.x, r1.x, l(1)
endloop
mov o0, l(0, 0, 0, 0)
ret
