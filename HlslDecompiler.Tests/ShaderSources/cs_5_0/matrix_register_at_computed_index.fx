cbuffer Transforms : register(b0)
{
	row_major float3x4 rows;
	float4x3 columns;
};

RWStructuredBuffer<float4> output : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.x % 3;
	output[sv_dispatchthreadid.x] = rows[t0] + transpose(columns)[t0] + columns[1][t0];
}
