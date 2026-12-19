struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint idx : IDX;
};

float4 main(PS_IN i) : SV_Target
{
	return float4(i.idx > 5 ? i.texcoord.w : i.texcoord.x, i.idx == 3 ? 7 : i.texcoord.y, i.idx > 5 ? i.texcoord.yw : float2(i.texcoord.z, 1));
}
