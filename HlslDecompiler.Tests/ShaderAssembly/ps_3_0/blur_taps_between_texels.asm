ps_3_0
def c1, 0.25, 0, 0, 0
def c2, -1.5, 0, -0.5, 0
dcl_texcoord v0.xy
dcl_2d s0
mov r0.xy, c0.xy
mad r1, r0.xyxy, c2.xyzy, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
add r1, r1, r2
mad r0, r0.xyxy, -c2.zwxw, v0.xyxy
texld r2, r0.xy, s0
texld r0, r0.zw, s0
add r1, r1, r2
add r0, r0, r1
mul oC0, r0, c1.x
