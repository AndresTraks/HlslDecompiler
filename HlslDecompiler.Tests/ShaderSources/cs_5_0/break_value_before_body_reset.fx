Texture1D<float> sdf;
RWTexture1D<float4> outTex : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = 0;
	float4 t1 = 0;
	for (int t2 = 0; t2 < 64; t2++) {
		float t3 = sdf.Load(int2((int)t0, 0)).x;
		if (t3 < 0.5) {
			t1 = float4(t0, (float)t2, 0, 1);
			break;
		}
		t0 += t3;
		t1 = 0;
	}
	outTex[sv_dispatchthreadid.x] = t1;
}
