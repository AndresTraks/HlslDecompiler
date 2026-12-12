ps_2_0
def c2, 4, 0.159154937, 0.25, -0.00138883968
def c3, 6.28318548, -3.14159274, -0.000000252398507, 0.0000247609005
def c4, 0.0416666418, -0.5, 1, -0.159154937
def c5, -0.00000155009923, -0.0000217013894, 0.00260416674, 0.000260416680
def c6, -0.0208333340, -0.125, 1, 0.5
dcl_pp t0.xyz
mov r0.w, c2.x
mad r0.xyz, t0.xyz, r0.www, c1.xxx
mad r0.xyz, r0.xyz, c2.yyy, c2.zzz
frc r0.xyz, r0.xyz
mad r0.xyz, r0.xyz, c3.xxx, c3.yyy
mul r0.xyz, r0.xyz, r0.xyz
mad r1.xyz, r0.xyz, c3.zzz, c3.www
mad r1.xyz, r0.xyz, r1.xyz, c2.www
mad r1.xyz, r0.xyz, r1.xyz, c4.xxx
mad r1.xyz, r0.xyz, r1.xyz, c4.yyy
mad_pp r0.xyz, r0.xyz, r1.xyz, c4.zzz
mul_pp r0.xyz, r0.xyz, c0.xyz
mad_pp r1.x, t0.z, -c4.w, -c4.y
frc r1.x, r1.x
mad_pp r1.x, r1.x, c3.x, c3.y
sincos r2.xy, r1.xx, c5.xy, c6.xy
rcp_pp r1.x, r2.x
mul_pp r0.w, r1.x, r2.y
mov_pp oC0, r0
