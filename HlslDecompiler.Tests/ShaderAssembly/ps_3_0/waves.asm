ps_3_0
def c3, -0.000000252398507, 0.0000247609005, -0.00138883968, 0.0416666418
def c4, -0.5, 1, 12, 0.5
def c5, 0.159154937, 0.25, 6.28318548, -3.14159274
def c6, 0.159154937, 0.5, 0.111408457, 0.25
def c7, 0, 0, 0, 0
dcl_texcoord v0.xy
dcl_color v1.xyz
mul r0.xy, c4.zz, v0.yx
mov r0.w, c4.w
mad r0.xy, c0.xx, -r0.ww, r0.xy
mad r0.xy, r0.xy, c6.xx, c6.yy
frc r0.xy, r0.xy
mad r0.xy, r0.xy, c5.zz, c5.ww
mul r0.xy, r0.xy, r0.xy
mad r0.zw, r0.xy, c3.xx, c3.yy
mad r0.zw, r0.xy, r0.zw, c3.zz
mad r0.zw, r0.xy, r0.zw, c3.ww
mad r0.zw, r0.xy, r0.zw, c4.xx
mad r0.xy, r0.xy, r0.zw, c4.yy
mov r1.x, c0.x
mad r0.zw, v0.xy, c1.xy, r1.xx
mad r0.zw, r0.zw, c5.xx, c5.yy
frc r0.zw, r0.zw
mad r0.zw, r0.zw, c5.zz, c5.ww
mul r0.zw, r0.zw, r0.zw
mad r1.xy, r0.zw, c3.xx, c3.yy
mad r1.xy, r0.zw, r1.xy, c3.zz
mad r1.xy, r0.zw, r1.xy, c3.ww
mad r1.xy, r0.zw, r1.xy, c4.xx
mad r0.zw, r0.zw, r1.xy, c4.yy
dp2add r0.x, r0.zw, r0.xy, c7.xx
mad r0.x, r0.x, c6.w, c6.y
mad r1, v0.xyxy, c6.z, c6.wwyy
frc r1, r1
mad r1, r1, c5.z, c5.w
mul r1, r1, r1
mad r2, r1, c3.x, c3.y
mad r2, r1, r2, c3.z
mad r2, r1, r2, c3.w
mad r2, r1, r2, c4.x
mad r1, r1, r2, c4.y
rcp r2.x, r1.z
rcp r2.y, r1.w
mul r0.yz, r1.xy, r2.xy
mul r1.xyz, r0.yyy, c2.xyz
mov_sat oC0.w, r0.z
mad oC0.xyz, v1.xyz, r0.xxx, r1.xyz
