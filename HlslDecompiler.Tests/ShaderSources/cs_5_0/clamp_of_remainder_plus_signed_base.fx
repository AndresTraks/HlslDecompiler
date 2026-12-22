cbuffer C : register(b0)
{
	int origin;
	uint width;
};

Texture2D src;
RWStructuredBuffer<float4> dst : register(u0);

struct CS_IN
{
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	int t0 = clamp((int)(i.sv_groupthreadid.x % 18 + origin), 0, (int)(width - 1));
	dst[64 * i.sv_groupid.x + i.sv_groupthreadid.x] = src.Load(int3(t0, 0, 0));
}
