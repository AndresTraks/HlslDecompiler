float4x4 faceViewProjection[6];

struct GS_IN
{
	float4 texcoord : TEXCOORD;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
	uint sv_rendertargetarrayindex : SV_RenderTargetArrayIndex;
};

[maxvertexcount(18)]
void main(triangle GS_IN i[3], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	[loop]
	for (int j = 0; j < 6; j++) {
		[loop]
		for (int k = 0; k < 3; k++) {
			o.sv_position = mul(i[k].texcoord, faceViewProjection[j]);
			o.texcoord = i[k].texcoord.xyz;
			o.sv_rendertargetarrayindex = j;
			stream.Append(o);
		}
		stream.RestartStrip();
	}
}
