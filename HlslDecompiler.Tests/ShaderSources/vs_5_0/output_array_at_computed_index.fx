cbuffer Weights : register(b0)
{
	uint count;
	float4 weights[4];
};

void main(float4 position : POSITION, out float4 sv_position : SV_Position, out float2 weight[4] : WEIGHT)
{
	for (uint t0 = 0; t0 < count; t0 = t0 + 1) {
		weight[t0] = weights[t0].xy;
	}
	sv_position = position;
}
