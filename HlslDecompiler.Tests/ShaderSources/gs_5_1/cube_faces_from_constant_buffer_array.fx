struct Face
{
	float4x4 viewProj;
};

ConstantBuffer<Face> faces[6] : register(b0, space1);

struct GS_IN
{
	float4 position : POSITION;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	uint sv_rendertargetarrayindex : SV_RenderTargetArrayIndex;
};

[maxvertexcount(18)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (uint t0 = 0; t0 < 6; t0++) {
		[loop]
		for (uint t1 = 0; t1 < 3; t1++) {
			o.sv_position = mul(i[t1].position, faces[t0].viewProj);
			o.sv_rendertargetarrayindex = t0;
			stream.Append(o);
		}
		stream.RestartStrip();
	}
}
