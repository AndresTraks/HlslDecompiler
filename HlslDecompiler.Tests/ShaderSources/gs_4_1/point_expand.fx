struct GS_IN
{
	float4 sv_position : SV_Position;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

[maxvertexcount(4)]
void main(point GS_IN i[1], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 4; j++) {
		o.sv_position = float4(i[0].sv_position.xy + (float)j, i[0].sv_position.zw);
		o.texcoord = (float)j;
		stream.Append(o);
	}
	stream.RestartStrip();
}
