cbuffer cb : register(b0)
{
	uint n;
	uint stride;
};

RWStructuredBuffer<uint> data : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.x * stride;
	uint t1 = t0 + stride;
	if (t1 < n) {
		data[t1] = data[t0] + data[t1];
	}
}
