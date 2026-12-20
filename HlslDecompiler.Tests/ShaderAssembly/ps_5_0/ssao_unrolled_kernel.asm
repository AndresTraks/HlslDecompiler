ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[25], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texture2d (float,float,float,float) t1
dcl_resource_texture2d (float,float,float,float) t2
dcl_input_ps linear v1.xy
dcl_output o0.x
dcl_temps 8
mov r0.w, l(1)
mov r1.w, l(1)
mul r2.xy, v1.xy, cb0[24].yz
sample_l_indexable(texture2d)(float,float,float,float) r2.xy, r2.xy, t2.xy, s0, l(0)
mov r2.z, l(0)
sample_l_indexable(texture2d)(float,float,float,float) r3.xyz, v1.xyx, t1.xyz, s0, l(0)
mad r3.xyz, r3.xyz, l(2, 2, 2, 0), l(-1, -1, -1, 0)
dp3 r2.w, r3.xyz, r3.xyz
rsq r2.w, r2.w
mul r3.xyz, r2.www, r3.xyz
dp2 r2.w, r2.xy, r3.xy
mad r2.xyz, -r3.xyz, r2.www, r2.xyz
dp3 r2.w, r2.xyz, r2.xyz
rsq r2.w, r2.w
mul r2.xyz, r2.www, r2.xyz
mul r4.xyz, r2.yzx, r3.zxy
mad r4.xyz, r3.yzx, r2.zxy, -r4.xyz
mul r5.xyz, r4.xyz, cb0[9].yyy
mad r5.xyz, cb0[9].xxx, r2.xyz, r5.xyz
mad r5.xyz, cb0[9].zzz, r3.xyz, r5.xyz
sample_l_indexable(texture2d)(float,float,float,float) r6.z, v1.x, t0.x, s0, l(0)
mad r6.xy, v1.xy, l(2, -2, 0, 0), l(-1, 1, 0, 0)
mov r6.w, l(1)
dp4 r7.x, r6, cb0[4]
dp4 r7.y, r6, cb0[5]
dp4 r7.z, r6, cb0[6]
dp4 r2.w, r6, cb0[7]
div r6.xyz, r7.xyz, r2.www
mad r1.xyz, r5.xyz, cb0[24].xxx, r6.xyz
dp4 r5.x, r1, cb0[0]
dp4 r5.y, r1, cb0[1]
dp4 r1.x, r1, cb0[3]
add r1.y, r1.z, l(-0.0250000004)
div r1.xz, r5.xy, r1.xx
mad r1.xz, r1.xz, l(0.5, 0, -0.5, 0), l(0.5, 0, 0.5, 0)
sample_l_indexable(texture2d)(float,float,float,float) r0.z, r1.x, t0.x, s0, l(0)
mad r0.xy, r1.xz, l(2, -2, 0, 0), l(-1, 1, 0, 0)
dp4 r1.x, r0, cb0[6]
dp4 r0.x, r0, cb0[7]
div r0.x, r1.x, r0.x
add r0.y, -r0.x, r6.z
ge r0.x, r1.y, r0.x
and r0.x, r0.x, l(0x3f800000)
div_sat r0.y, cb0[24].x, |r0.y|
mad r0.z, r0.y, l(-2), l(3)
mul r0.y, r0.y, r0.y
mul r0.y, r0.y, r0.z
mul r0.x, r0.y, r0.x
mov r1.w, l(1)
mov r5.w, l(1)
mul r0.yzw, r4.xyz, cb0[8].yyy
mad r0.yzw, cb0[8].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[8].zzz, r3.xyz, r0.yzw
mad r5.xyz, r0.yzw, cb0[24].xxx, r6.xyz
dp4 r7.x, r5, cb0[0]
dp4 r7.y, r5, cb0[1]
dp4 r0.y, r5, cb0[3]
add r0.z, r5.z, l(-0.0250000004)
div r0.yw, r7.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mov r1.w, l(1)
mov r5.w, l(1)
mul r0.yzw, r4.xyz, cb0[10].yyy
mad r0.yzw, cb0[10].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[10].zzz, r3.xyz, r0.yzw
mad r5.xyz, r0.yzw, cb0[24].xxx, r6.xyz
dp4 r7.x, r5, cb0[0]
dp4 r7.y, r5, cb0[1]
dp4 r0.y, r5, cb0[3]
add r0.z, r5.z, l(-0.0250000004)
div r0.yw, r7.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mov r1.w, l(1)
mov r5.w, l(1)
mul r0.yzw, r4.xyz, cb0[11].yyy
mad r0.yzw, cb0[11].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[11].zzz, r3.xyz, r0.yzw
mad r5.xyz, r0.yzw, cb0[24].xxx, r6.xyz
dp4 r7.x, r5, cb0[0]
dp4 r7.y, r5, cb0[1]
dp4 r0.y, r5, cb0[3]
add r0.z, r5.z, l(-0.0250000004)
div r0.yw, r7.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mov r1.w, l(1)
mov r5.w, l(1)
mul r0.yzw, r4.xyz, cb0[12].yyy
mad r0.yzw, cb0[12].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[12].zzz, r3.xyz, r0.yzw
mad r5.xyz, r0.yzw, cb0[24].xxx, r6.xyz
dp4 r7.x, r5, cb0[0]
dp4 r7.y, r5, cb0[1]
dp4 r0.y, r5, cb0[3]
add r0.z, r5.z, l(-0.0250000004)
div r0.yw, r7.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mov r1.w, l(1)
mov r5.w, l(1)
mul r0.yzw, r4.xyz, cb0[13].yyy
mad r0.yzw, cb0[13].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[13].zzz, r3.xyz, r0.yzw
mad r5.xyz, r0.yzw, cb0[24].xxx, r6.xyz
dp4 r7.x, r5, cb0[0]
dp4 r7.y, r5, cb0[1]
dp4 r0.y, r5, cb0[3]
add r0.z, r5.z, l(-0.0250000004)
div r0.yw, r7.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mov r1.w, l(1)
mov r5.w, l(1)
mul r0.yzw, r4.xyz, cb0[14].yyy
mad r0.yzw, cb0[14].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[14].zzz, r3.xyz, r0.yzw
mad r5.xyz, r0.yzw, cb0[24].xxx, r6.xyz
dp4 r7.x, r5, cb0[0]
dp4 r7.y, r5, cb0[1]
dp4 r0.y, r5, cb0[3]
add r0.z, r5.z, l(-0.0250000004)
div r0.yw, r7.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mov r1.w, l(1)
mul r0.yzw, r4.xyz, cb0[15].yyy
mad r0.yzw, cb0[15].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[15].zzz, r3.xyz, r0.yzw
mad r5.xyz, r0.yzw, cb0[24].xxx, r6.xyz
mov r5.w, l(1)
dp4 r7.x, r5, cb0[0]
dp4 r7.y, r5, cb0[1]
dp4 r0.y, r5, cb0[3]
add r0.z, r5.z, l(-0.0250000004)
div r0.yw, r7.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mul r0.yzw, r4.xyz, cb0[16].yyy
mad r0.yzw, cb0[16].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[16].zzz, r3.xyz, r0.yzw
mad r1.xyz, r0.yzw, cb0[24].xxx, r6.xyz
mov r1.w, l(1)
dp4 r5.x, r1, cb0[0]
dp4 r5.y, r1, cb0[1]
dp4 r0.y, r1, cb0[3]
add r0.z, r1.z, l(-0.0250000004)
div r0.yw, r5.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
mov r1.w, l(1)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mul r0.yzw, r4.xyz, cb0[17].yyy
mad r0.yzw, cb0[17].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[17].zzz, r3.xyz, r0.yzw
mad r1.xyz, r0.yzw, cb0[24].xxx, r6.xyz
mov r1.w, l(1)
dp4 r5.x, r1, cb0[0]
dp4 r5.y, r1, cb0[1]
dp4 r0.y, r1, cb0[3]
add r0.z, r1.z, l(-0.0250000004)
div r0.yw, r5.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
mov r1.w, l(1)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mul r0.yzw, r4.xyz, cb0[18].yyy
mad r0.yzw, cb0[18].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[18].zzz, r3.xyz, r0.yzw
mad r1.xyz, r0.yzw, cb0[24].xxx, r6.xyz
mov r1.w, l(1)
dp4 r5.x, r1, cb0[0]
dp4 r5.y, r1, cb0[1]
dp4 r0.y, r1, cb0[3]
add r0.z, r1.z, l(-0.0250000004)
div r0.yw, r5.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
mov r1.w, l(1)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mul r0.yzw, r4.xyz, cb0[19].yyy
mad r0.yzw, cb0[19].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[19].zzz, r3.xyz, r0.yzw
mad r1.xyz, r0.yzw, cb0[24].xxx, r6.xyz
mov r1.w, l(1)
dp4 r5.x, r1, cb0[0]
dp4 r5.y, r1, cb0[1]
dp4 r0.y, r1, cb0[3]
add r0.z, r1.z, l(-0.0250000004)
div r0.yw, r5.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
mov r1.w, l(1)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mul r0.yzw, r4.xyz, cb0[20].yyy
mad r0.yzw, cb0[20].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[20].zzz, r3.xyz, r0.yzw
mad r1.xyz, r0.yzw, cb0[24].xxx, r6.xyz
mov r1.w, l(1)
dp4 r5.x, r1, cb0[0]
dp4 r5.y, r1, cb0[1]
dp4 r0.y, r1, cb0[3]
add r0.z, r1.z, l(-0.0250000004)
div r0.yw, r5.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
mov r1.w, l(1)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mul r0.yzw, r4.xyz, cb0[21].yyy
mad r0.yzw, cb0[21].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[21].zzz, r3.xyz, r0.yzw
mad r1.xyz, r0.yzw, cb0[24].xxx, r6.xyz
mov r1.w, l(1)
dp4 r5.x, r1, cb0[0]
dp4 r5.y, r1, cb0[1]
dp4 r0.y, r1, cb0[3]
add r0.z, r1.z, l(-0.0250000004)
div r0.yw, r5.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
mov r1.w, l(1)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mul r0.yzw, r4.xyz, cb0[22].yyy
mul r1.xyz, r4.xyz, cb0[23].yyy
mad r1.xyz, cb0[23].xxx, r2.xyz, r1.xyz
mad r0.yzw, cb0[22].xxx, r2.xyz, r0.yzw
mad r0.yzw, cb0[22].zzz, r3.xyz, r0.yzw
mad r1.xyz, cb0[23].zzz, r3.xyz, r1.xyz
mad r1.xyz, r1.xyz, cb0[24].xxx, r6.xyz
mad r2.xyz, r0.yzw, cb0[24].xxx, r6.xyz
mov r2.w, l(1)
dp4 r3.x, r2, cb0[0]
dp4 r3.y, r2, cb0[1]
dp4 r0.y, r2, cb0[3]
add r0.z, r2.z, l(-0.0250000004)
div r0.yw, r3.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r2.z, r0.y, t0.x, s0, l(0)
mad r2.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
mov r2.w, l(1)
dp4 r0.y, r2, cb0[6]
dp4 r0.w, r2, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mov r1.w, l(1)
dp4 r2.x, r1, cb0[0]
dp4 r2.y, r1, cb0[1]
dp4 r0.y, r1, cb0[3]
add r0.z, r1.z, l(-0.0250000004)
div r0.yw, r2.xy, r0.yy
mad r0.yw, r0.yw, l(0, 0.5, 0, -0.5), l(0, 0.5, 0, 0.5)
sample_l_indexable(texture2d)(float,float,float,float) r1.z, r0.y, t0.x, s0, l(0)
mad r1.xy, r0.yw, l(2, -2, 0, 0), l(-1, 1, 0, 0)
mov r1.w, l(1)
dp4 r0.y, r1, cb0[6]
dp4 r0.w, r1, cb0[7]
div r0.y, r0.y, r0.w
add r0.w, -r0.y, r6.z
ge r0.y, r0.z, r0.y
and r0.y, r0.y, l(0x3f800000)
div_sat r0.z, cb0[24].x, |r0.w|
mad r0.w, r0.z, l(-2), l(3)
mul r0.z, r0.z, r0.z
mul r0.z, r0.z, r0.w
mad r0.x, r0.y, r0.z, r0.x
mad o0.x, -r0.x, l(0.0625), l(1)
ret
