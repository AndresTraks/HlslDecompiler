float bias;

static const float4 icb[5] =
{
	float4(1.5, 0, 0, 0),
	float4(2, 0, 0, 0),
	float4(4, 0, 0, 0),
	float4(8, 0, 0, 0),
	float4(12, 0, 0, 0),
};

Texture2D<float> heights;
RWStructuredBuffer<float> results : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = 22.5;
	int t1 = 0;
	for (uint t2 = 0; t2 < 5; t2 = t2 + 1) {
		float t3 = heights.Load(int3(t2 + sv_dispatchthreadid.x, sv_dispatchthreadid.y, 0)).x - bias;
		if (icb[t2].x < t0 && t0 < abs(t3)) {
			t0 = icb[t2].x;
			t1 = ((float)sign(t3) == bias ? -1 : 0);
		}
	}
	results[sv_dispatchthreadid.x] = asfloat(t1 & asint(0.5 * t0));
}
