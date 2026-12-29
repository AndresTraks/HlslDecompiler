int radius;

Texture2D src;
RWTexture2D<float4> o : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 t0 = src.Load(int3(sv_dispatchthreadid.xy, 0));
	int t1 = -radius;
	float4 t2 = 0;
	float t3 = 0;
	for (int i = t1; i <= radius; i++) {
		int t5 = i * -i;
		for (int j = t1; j <= radius; j++) {
			float t7 = exp(0.100000001 * (float)(j * -j + t5));
			float4 t8 = src.Load(int3(int2(j, i) + sv_dispatchthreadid.xy, 0));
			float4 t9 = t8 - t0;
			float t10 = exp(-10 * dot(t9, t9));
			float t11 = t7 * t10;
			t2 += t8 * t11;
			t3 += t11;
		}
	}
	o[sv_dispatchthreadid.xy] = t2 / t3;
}
