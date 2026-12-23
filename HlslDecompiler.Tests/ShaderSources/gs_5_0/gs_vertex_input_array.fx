struct GS_IN
{
	float4 sv_position : SV_Position;
	float weights[2] : WEIGHTS;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 keys[2] : KEYS;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[unroll]
	for (int k = 0; k <= 2; k++) {
		o.sv_position = i[k].sv_position;
		o.keys[0] = float2(i[k].weights[0], i[k].weights[1]);
		o.keys[1] = float2(i[k].weights[1], k);
		stream.Append(o);
	}
}
