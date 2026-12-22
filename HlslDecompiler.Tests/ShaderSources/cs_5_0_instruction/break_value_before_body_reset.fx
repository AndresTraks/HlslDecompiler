Texture1D<float> sdf;
RWTexture1D<float4> outTex : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	float4 r1;
	float4 r2;
	int2 r3;
	r0.yzw = int3(0, 0, 0);
	r1.zw = float2(0, 1);
	r2 = float4(0, 0, 0, 0);
	r1.x = 0;
	r3.x = 0;
	while (true) {
		r3.y = (r3.x >= 64) ? -1 : 0;
		if (r3.y != 0) break;
		r0.x = (int)r1.x;
		r0.x = asint(sdf.Load(r0.xy).x);
		r3.y = (asfloat(r0.x) < 0.5) ? -1 : 0;
		if (r3.y != 0) {
			r1.y = (float)r3.x;
			r2 = r1;
			break;
		}
		r1.x = asfloat(r0.x) + r1.x;
		r3.x = r3.x + 1;
		r2 = float4(0, 0, 0, 0);
	}
	outTex[sv_dispatchthreadid.x] = r2;
}
