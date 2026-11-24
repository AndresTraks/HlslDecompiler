cbuffer C : register(b0)
{
	uint n;
	int k;
};

StructuredBuffer<uint> s : register(t0);
RWStructuredBuffer<float> o : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int t0 = sv_dispatchthreadid.x - 4;
	uint t1 = s[sv_dispatchthreadid.x];
	o[sv_dispatchthreadid.x] = (float)(int)t1 + (float)t0 + (float)t1 + (float)(int)(n - 9) + (float)(uint)t0;
}
