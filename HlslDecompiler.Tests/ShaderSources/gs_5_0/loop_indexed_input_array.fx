struct GS_IN
{
	float4 sv_position : SV_Position;
	float4 color : COLOR;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float4 color : COLOR;
};

[maxvertexcount(8)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 3; j++) {
		float t1 = (float)j;
		[loop]
		for (int k = 0; k < 2; k++) {
			o.sv_position = t1 + i[k].sv_position;
			o.color = float4(i[2 - k].color.x, i[2 - k].color.y, i[2 - k].color.z, i[2 - k].color.w);
			stream.Append(o);
		}
		if (j == 1) {
			stream.RestartStrip();
		}
	}
	o.sv_position = i[0].sv_position;
	o.color = i[0].color;
	stream.Append(o);
	stream.RestartStrip();
}
