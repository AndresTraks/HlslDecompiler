ps_3_0
def c1, 0.125, 0, 0, 0
def c2, -0.379999995, 0.280000001, 0.970000029, 0.75
def c3, -0.910000026, 0.460000008, -0.810000002, -0.879999995
def c4, -0.0900000036, -0.930000007, 0.340000004, 0.289999992
def c5, -0.939999998, -0.400000006, 0.939999998, -0.769999981
dcl_texcoord v0.xy
dcl_2d s0
mov r0.xy, c0.xy
mad r1, r0.xyxy, c5, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
add r1, r1, r2
mad r2, r0.xyxy, c4, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
add r1, r1, r3
add r1, r2, r1
mad r2, r0.xyxy, c3, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
add r1, r1, r3
add r1, r2, r1
mad r0, r0.xyxy, c2, v0.xyxy
texld r2, r0.xy, s0
texld r0, r0.zw, s0
add r1, r1, r2
add r0, r0, r1
mul oC0, r0, c1.x
