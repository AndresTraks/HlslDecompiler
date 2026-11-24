float bias;

Texture2D<float> heights;
RWStructuredBuffer<float> results : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = 22.5;
	int t1 = 0;
	for (uint t2 = 1; t2 < 6; t2 = t2 + 1) {
		float t3 = heights.Load(int3(t2 + sv_dispatchthreadid.x, sv_dispatchthreadid.y, 0)).x - bias;
		float t4 = abs(t3);
		t1 = t0 < t4 ? (t3 > 0 ? -1 : 0) : t1;
		t0 = t0 < t4 ? t4 : t0;
	}
	results[sv_dispatchthreadid.x] = asfloat(t1 & asint(0.5 * t0));
}
