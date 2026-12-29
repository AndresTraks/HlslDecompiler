cbuffer Weights : register(b0)
{
	uint count;
	float4 weights[4];
};

void main(float4 position : POSITION, out float4 sv_position : SV_Position, out float2 weight[4] : WEIGHT)
{
	for (uint i = 0; i < count; i++) {
		weight[i] = weights[i].xy;
	}
	sv_position = position;
}
