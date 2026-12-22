ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texture2darray (float,float,float,float) t1
dcl_input_ps linear v1.xy
dcl_output o0
dcl_temps 4
mov r0.z, l(0)
mul r1, v1.xyxy, cb0[0].yyxx
mov r0.xy, r1.zw
sample_indexable(texture2darray)(float,float,float,float) r0.xyz, r0.xyz, t1.xyz, s0
mov r1.z, l(1)
sample_indexable(texture2darray)(float,float,float,float) r1.xyz, r1.xyz, t1.xyz, s0
sample_indexable(texture2d)(float,float,float,float) r2, v1.xyxx, t0, s0
dp4 r0.w, r2, l(1, 1, 1, 1)
div r2, r2, r0.w
mul r1.xyz, r1.xyz, r2.yyy
mad r0.xyz, r0.xyz, r2.xxx, r1.xyz
mov r1.z, l(2)
mul r3, v1.xyxy, cb0[0].wwzz
mov r1.xy, r3.zw
sample_indexable(texture2darray)(float,float,float,float) r1.xyz, r1.xyz, t1.xyz, s0
mad r0.xyz, r1.xyz, r2.zzz, r0.xyz
mov r3.z, l(3)
sample_indexable(texture2darray)(float,float,float,float) r1.xyz, r3.xyz, t1.xyz, s0
mad o0.xyz, r1.xyz, r2.www, r0.xyz
mov o0.w, l(1)
ret
