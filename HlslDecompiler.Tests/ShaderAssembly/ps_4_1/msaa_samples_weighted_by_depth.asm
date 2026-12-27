ps_4_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2dms(8) (float,float,float,float) t0
dcl_resource_texture2dms(8) (float,float,float,float) t1
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
dcl_temps 3
ftoi r0.xy, v0.xy
mov r0.zw, l(0, 0, 0, 0)
ldms r1.x, r0.x, t1.x, l(1)
add r1.x, r1.x, -cb0[0].x
add r1.x, -|r1.x|, l(1)
max r1.x, r1.x, l(0)
ldms r1.yzw, r0.yww, t0.xyz, l(1)
mul r1.yzw, r1.xxx, r1.yzw
ldms r2.x, r0.x, t1.x, l(0)
add r2.x, r2.x, -cb0[0].x
add r2.x, -|r2.x|, l(1)
max r2.x, r2.x, l(0)
ldms r2.yzw, r0.yww, t0.xyz, l(0)
mad r1.yzw, r2.yzw, r2.xxx, r1.yzw
add r1.x, r1.x, r2.x
ldms r2.x, r0.x, t1.x, l(2)
add r2.x, r2.x, -cb0[0].x
add r2.x, -|r2.x|, l(1)
max r2.x, r2.x, l(0)
ldms r2.yzw, r0.yww, t0.xyz, l(2)
mad r1.yzw, r2.yzw, r2.xxx, r1.yzw
add r1.x, r1.x, r2.x
ldms r2.x, r0.x, t1.x, l(3)
add r2.x, r2.x, -cb0[0].x
add r2.x, -|r2.x|, l(1)
max r2.x, r2.x, l(0)
ldms r2.yzw, r0.yww, t0.xyz, l(3)
mad r1.yzw, r2.yzw, r2.xxx, r1.yzw
add r1.x, r1.x, r2.x
ldms r2.x, r0.x, t1.x, l(4)
add r2.x, r2.x, -cb0[0].x
add r2.x, -|r2.x|, l(1)
max r2.x, r2.x, l(0)
ldms r2.yzw, r0.yww, t0.xyz, l(4)
mad r1.yzw, r2.yzw, r2.xxx, r1.yzw
add r1.x, r1.x, r2.x
ldms r2.x, r0.x, t1.x, l(5)
add r2.x, r2.x, -cb0[0].x
add r2.x, -|r2.x|, l(1)
max r2.x, r2.x, l(0)
ldms r2.yzw, r0.yww, t0.xyz, l(5)
mad r1.yzw, r2.yzw, r2.xxx, r1.yzw
add r1.x, r1.x, r2.x
ldms r2.x, r0.x, t1.x, l(6)
add r2.x, r2.x, -cb0[0].x
add r2.x, -|r2.x|, l(1)
max r2.x, r2.x, l(0)
ldms r2.yzw, r0.yww, t0.xyz, l(6)
mad r1.yzw, r2.yzw, r2.xxx, r1.yzw
add r1.x, r1.x, r2.x
ldms r2.x, r0.x, t1.x, l(7)
ldms r0.xyz, r0.xyz, t0.xyz, l(7)
add r0.w, r2.x, -cb0[0].x
add r0.w, -|r0.w|, l(1)
max r0.w, r0.w, l(0)
mad r0.xyz, r0.xyz, r0.www, r1.yzw
add r0.w, r0.w, r1.x
max r0.w, r0.w, l(0.0000999999975)
div o0.xyz, r0.xyz, r0.www
mov o0.w, l(1)
ret
