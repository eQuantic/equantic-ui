#include <metal_stdlib>
#include <metal_math>
#include <metal_texture>
using namespace metal;

#line 90 "core"
struct vertexOutput_0
{
    float4 output_0 [[position]];
};


#line 8 "Sdf.slang"
struct DrawUniforms_0
{
    float4 inv0_0;
    float4 inv1_0;
    float4 rect_0;
    float4 radii_0;
    float4 colorA_0;
    float4 colorB_0;
    float4 gradient_0;
    float4 flags_0;
    float4 clipRect_0;
    float4 clipRadii_0;
};


#line 1084 "core"
struct KernelContext_0
{
    DrawUniforms_0 constant* u_0;
    texture2d<float, access::sample> coverageTexture_0;
    texture2d<float, access::sample> colorTexture_0;
    sampler textureSampler_0;
};


#line 117 "Sdf.slang"
[[vertex]] vertexOutput_0 fullscreen_vertex(uint vid_0 [[vertex_id]], DrawUniforms_0 constant* u_1 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_1 [[texture(0)]], texture2d<float, access::sample> colorTexture_1 [[texture(1)]], sampler textureSampler_1 [[sampler(0)]])
{

#line 117
    thread KernelContext_0 kernelContext_0;

#line 117
    (&kernelContext_0)->u_0 = u_1;

#line 117
    (&kernelContext_0)->coverageTexture_0 = coverageTexture_1;

#line 117
    (&kernelContext_0)->colorTexture_0 = colorTexture_1;

#line 117
    (&kernelContext_0)->textureSampler_0 = textureSampler_1;


    array<float2, int(3)> positions_0 = { float2(-1.0f, -1.0f), float2(3.0f, -1.0f), float2(-1.0f, 3.0f) };

#line 120
    vertexOutput_0 _S1 = { float4(positions_0[vid_0], 0.0f, 1.0f) };
    return _S1;
}


#line 79
float sdAnnularSector_0(float2 p_0, float innerRadius_0, float outerRadius_0, float startAngle_0, float endAngle_0, float rounding_0)
{

    float rIn_0 = innerRadius_0 + rounding_0;
    float rOut_0 = outerRadius_0 - rounding_0;
    float mid_0 = (startAngle_0 + endAngle_0) / 2.0f;
    float half_0 = (endAngle_0 - startAngle_0) / 2.0f;

    float cosMid_0 = cos(mid_0);
    float sinMid_0 = sin(mid_0);
    float _S2 = p_0.x;

#line 89
    float _S3 = p_0.y;

#line 89
    float qx_0 = cosMid_0 * _S2 + sinMid_0 * _S3;
    float qy_0 = abs(- sinMid_0 * _S2 + cosMid_0 * _S3);
    float r_0 = sqrt(qx_0 * qx_0 + qy_0 * qy_0);

    float sinHalf_0 = sin(half_0);
    float cosHalf_0 = cos(half_0);
    float w_0 = qx_0 * sinHalf_0 - qy_0 * cosHalf_0;

#line 95
    float d_0;


    if(w_0 >= rounding_0)
    {

#line 98
        d_0 = max(max(rIn_0 - r_0, r_0 - rOut_0), rounding_0 - w_0);

#line 98
    }
    else
    {

#line 105
        float _S4 = rounding_0 * rounding_0;

#line 104
        float s_0 = clamp(qx_0 * cosHalf_0 + qy_0 * sinHalf_0, sqrt(max(rIn_0 * rIn_0 - _S4, 0.0f)), sqrt(max(rOut_0 * rOut_0 - _S4, 0.0f)));

#line 109
        float dx_0 = qx_0 - (s_0 * cosHalf_0 + rounding_0 * sinHalf_0);
        float dy_0 = qy_0 - (s_0 * sinHalf_0 - rounding_0 * cosHalf_0);

#line 110
        d_0 = sqrt(dx_0 * dx_0 + dy_0 * dy_0);

#line 98
    }

#line 113
    return d_0 - rounding_0;
}


#line 63
float sdRoundedRect_0(float2 p_1, float2 halfSize_0, float4 radii_1)
{

#line 63
    float r_1;


    if((p_1.x) >= 0.0f)
    {

#line 66
        if((p_1.y) >= 0.0f)
        {

#line 66
            r_1 = radii_1.z;

#line 66
        }
        else
        {

#line 66
            r_1 = radii_1.y;

#line 66
        }

#line 66
    }
    else
    {

#line 67
        if((p_1.y) >= 0.0f)
        {

#line 67
            r_1 = radii_1.w;

#line 67
        }
        else
        {

#line 67
            r_1 = radii_1.x;

#line 67
        }

#line 66
    }

    float2 q_0 = abs(p_1) - (halfSize_0 - float2(r_1) );


    return length(max(q_0, float2(0.0f) )) + min(max(q_0.x, q_0.y), 0.0f) - r_1;
}


#line 55
float4 gradientColor_0(float4 from_0, float4 to_0, float t_0, float premultiplied_0)
{
    if(premultiplied_0 < 0.5f)
    {

#line 57
        return mix(from_0, to_0, float4(t_0) );
    }

#line 58
    float _S5 = from_0.w;

#line 58
    float _S6 = to_0.w;

#line 58
    float4 mixed_0 = mix(float4(from_0.xyz * float3(_S5) , _S5), float4(to_0.xyz * float3(_S6) , _S6), float4(t_0) );
    float _S7 = mixed_0.w;

#line 59
    float4 _S8;

#line 59
    if(_S7 > 0.0f)
    {

#line 59
        _S8 = float4(mixed_0.xyz / float3(_S7) , _S7);

#line 59
    }
    else
    {

#line 59
        _S8 = float4(0.0f, 0.0f, 0.0f, 0.0f);

#line 59
    }

#line 59
    return _S8;
}


#line 59
struct pixelOutput_0
{
    float4 output_1 [[color(0)]];
};


#line 125
[[fragment]] pixelOutput_0 sdf_fragment(float4 position_0 [[position]], DrawUniforms_0 constant* u_2 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_2 [[texture(0)]], texture2d<float, access::sample> colorTexture_2 [[texture(1)]], sampler textureSampler_2 [[sampler(0)]])
{

#line 125
    thread KernelContext_0 kernelContext_1;

#line 125
    (&kernelContext_1)->u_0 = u_2;

#line 125
    (&kernelContext_1)->coverageTexture_0 = coverageTexture_2;

#line 125
    (&kernelContext_1)->colorTexture_0 = colorTexture_2;

#line 125
    (&kernelContext_1)->textureSampler_0 = textureSampler_2;


    float2 pixel_0 = position_0.xy;

    float _S9 = pixel_0.x;

#line 130
    float _S10 = pixel_0.y;

#line 130
    float _S11 = _S9 * u_2->inv0_0.x + _S10 * u_2->inv0_0.y + u_2->inv0_0.z;
    float _S12 = _S9 * u_2->inv1_0.x + _S10 * u_2->inv1_0.y + u_2->inv1_0.z;

#line 129
    float2 local_0 = float2(_S11, _S12);

#line 129
    bool _S13;

#line 135
    if((u_2->flags_0.x) > 2.5f)
    {

#line 135
        _S13 = (u_2->flags_0.x) < 3.5f;

#line 135
    }
    else
    {

#line 135
        _S13 = false;

#line 135
    }

#line 135
    float d_1;

#line 135
    if(_S13)
    {

#line 135
        d_1 = sdAnnularSector_0(local_0 - (&kernelContext_1)->u_0->rect_0.xy, (&kernelContext_1)->u_0->radii_0.x, (&kernelContext_1)->u_0->rect_0.z, (&kernelContext_1)->u_0->radii_0.y, (&kernelContext_1)->u_0->radii_0.z, (&kernelContext_1)->u_0->radii_0.w);

#line 135
    }
    else
    {



        float d_2 = sdRoundedRect_0(local_0 - (&kernelContext_1)->u_0->rect_0.xy, (&kernelContext_1)->u_0->rect_0.zw, (&kernelContext_1)->u_0->radii_0);
        if((u_2->flags_0.x) > 0.5f)
        {

#line 142
            _S13 = (u_2->flags_0.x) < 1.5f;

#line 142
        }
        else
        {

#line 142
            _S13 = false;

#line 142
        }

#line 142
        if(_S13)
        {

#line 142
            d_1 = abs(d_2) - u_2->inv1_0.w / 2.0f;

#line 142
        }
        else
        {

#line 142
            d_1 = d_2;

#line 142
        }

#line 135
    }

#line 147
    if((u_2->flags_0.x) > 1.5f)
    {

#line 147
        _S13 = (u_2->flags_0.x) < 2.5f;

#line 147
    }
    else
    {

#line 147
        _S13 = false;

#line 147
    }

#line 147
    float coverage_0;

#line 147
    if(_S13)
    {

        float sigma_0 = u_2->inv1_0.w * u_2->inv0_0.w / 2.0f;
        if(sigma_0 <= 0.0f)
        {

#line 151
            coverage_0 = clamp(0.5f - d_1 * u_2->inv0_0.w, 0.0f, 1.0f);

#line 151
        }
        else
        {



            float t_1 = clamp((d_1 * u_2->inv0_0.w + 1.5f * sigma_0) / (3.0f * sigma_0), 0.0f, 1.0f);

#line 157
            coverage_0 = 1.0f - t_1 * t_1 * (3.0f - 2.0f * t_1);

#line 151
        }

#line 147
    }
    else
    {

#line 147
        coverage_0 = clamp(0.5f - d_1 * u_2->inv0_0.w, 0.0f, 1.0f);

#line 147
    }

#line 165
    if(coverage_0 <= 0.0f)
    {

#line 165
        discard_fragment();

#line 165
    }



    if((u_2->flags_0.z) > 0.5f)
    {

        float coverage_1 = coverage_0 * clamp(0.5f - sdRoundedRect_0(pixel_0 - (&kernelContext_1)->u_0->clipRect_0.xy, (&kernelContext_1)->u_0->clipRect_0.zw, (&kernelContext_1)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_1 <= 0.0f)
        {

#line 173
            discard_fragment();

#line 173
        }

#line 173
        coverage_0 = coverage_1;

#line 169
    }

#line 178
    float4 _S14 = (&kernelContext_1)->u_0->colorA_0;

#line 178
    float dx_1;

#line 178
    float4 srgb_0;
    if((u_2->flags_0.y) > 1.5f)
    {

        if(((&kernelContext_1)->u_0->gradient_0.z) <= 0.0f)
        {

#line 182
            dx_1 = 0.0f;

#line 182
        }
        else
        {

#line 182
            dx_1 = (_S11 - (&kernelContext_1)->u_0->gradient_0.x) / (&kernelContext_1)->u_0->gradient_0.z;

#line 182
        }

#line 182
        float dy_1;
        if(((&kernelContext_1)->u_0->gradient_0.w) <= 0.0f)
        {

#line 183
            dy_1 = 0.0f;

#line 183
        }
        else
        {

#line 183
            dy_1 = (_S12 - (&kernelContext_1)->u_0->gradient_0.y) / (&kernelContext_1)->u_0->gradient_0.w;

#line 183
        }

#line 183
        srgb_0 = gradientColor_0((&kernelContext_1)->u_0->colorA_0, (&kernelContext_1)->u_0->colorB_0, clamp(sqrt(dx_1 * dx_1 + dy_1 * dy_1), 0.0f, 1.0f), u_2->flags_0.w);

#line 179
    }
    else
    {

#line 187
        if((u_2->flags_0.y) > 0.5f)
        {
            float2 axis_0 = (&kernelContext_1)->u_0->gradient_0.zw - (&kernelContext_1)->u_0->gradient_0.xy;
            float len2_0 = dot(axis_0, axis_0);
            if(len2_0 <= 0.0f)
            {

#line 191
                dx_1 = 0.0f;

#line 191
            }
            else
            {

#line 191
                dx_1 = clamp(dot(local_0 - (&kernelContext_1)->u_0->gradient_0.xy, axis_0) / len2_0, 0.0f, 1.0f);

#line 191
            }

#line 191
            srgb_0 = gradientColor_0((&kernelContext_1)->u_0->colorA_0, (&kernelContext_1)->u_0->colorB_0, dx_1, u_2->flags_0.w);

#line 187
        }
        else
        {

#line 187
            srgb_0 = _S14;

#line 187
        }

#line 179
    }

#line 197
    float a_0 = srgb_0.w * coverage_0;

#line 197
    pixelOutput_0 _S15 = { float4(srgb_0.xyz * float3(a_0) , a_0) };
    return _S15;
}


#line 198
struct pixelOutput_1
{
    float4 output_2 [[color(0)]];
};



[[fragment]] pixelOutput_1 textured_fragment(float4 position_1 [[position]], DrawUniforms_0 constant* u_3 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_3 [[texture(0)]], texture2d<float, access::sample> colorTexture_3 [[texture(1)]], sampler textureSampler_3 [[sampler(0)]])
{

#line 205
    thread KernelContext_0 kernelContext_2;

#line 205
    (&kernelContext_2)->u_0 = u_3;

#line 205
    (&kernelContext_2)->coverageTexture_0 = coverageTexture_3;

#line 205
    (&kernelContext_2)->colorTexture_0 = colorTexture_3;

#line 205
    (&kernelContext_2)->textureSampler_0 = textureSampler_3;

    float2 pixel_1 = position_1.xy;

    float _S16 = pixel_1.x;

#line 209
    float _S17 = pixel_1.y;

#line 209
    float _S18 = _S16 * u_3->inv0_0.x + _S17 * u_3->inv0_0.y + u_3->inv0_0.z;
    float _S19 = _S16 * u_3->inv1_0.x + _S17 * u_3->inv1_0.y + u_3->inv1_0.z;

#line 208
    float2 local_1 = float2(_S18, _S19);

#line 214
    float2 uv_0 = (local_1 - (u_3->rect_0.xy - u_3->rect_0.zw)) / (u_3->rect_0.zw * float2(2.0f) );
    float _S20 = uv_0.x;

#line 215
    bool _S21;

#line 215
    if(_S20 < 0.0f)
    {

#line 215
        _S21 = true;

#line 215
    }
    else
    {

#line 215
        _S21 = _S20 >= 1.0f;

#line 215
    }

#line 215
    if(_S21)
    {

#line 215
        _S21 = true;

#line 215
    }
    else
    {

#line 215
        _S21 = (uv_0.y) < 0.0f;

#line 215
    }

#line 215
    if(_S21)
    {

#line 215
        _S21 = true;

#line 215
    }
    else
    {

#line 215
        _S21 = (uv_0.y) >= 1.0f;

#line 215
    }

#line 215
    if(_S21)
    {

#line 215
        discard_fragment();

#line 215
    }



    int3 _S22 = int3(min(int((&kernelContext_2)->u_0->gradient_0.x) - int(1), int(_S20 * (&kernelContext_2)->u_0->gradient_0.x)), min(int((&kernelContext_2)->u_0->gradient_0.y) - int(1), int(uv_0.y * (&kernelContext_2)->u_0->gradient_0.y)), int(0));

#line 219
    float coverage_2 = (((&kernelContext_2)->coverageTexture_0).read(vec<uint,2>(((_S22)).xy), uint(((_S22)).z)).x);
    if(coverage_2 <= 0.0f)
    {

#line 220
        discard_fragment();

#line 220
    }

#line 220
    float coverage_3;

    if(((&kernelContext_2)->u_0->flags_0.z) > 0.5f)
    {

        float coverage_4 = coverage_2 * clamp(0.5f - sdRoundedRect_0(pixel_1 - (&kernelContext_2)->u_0->clipRect_0.xy, (&kernelContext_2)->u_0->clipRect_0.zw, (&kernelContext_2)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_4 <= 0.0f)
        {

#line 226
            discard_fragment();

#line 226
        }

#line 226
        coverage_3 = coverage_4;

#line 222
    }
    else
    {

#line 222
        coverage_3 = coverage_2;

#line 222
    }

#line 234
    float4 _S23 = (&kernelContext_2)->u_0->colorA_0;

#line 234
    float dx_2;

#line 234
    float4 srgb_1;
    if(((&kernelContext_2)->u_0->flags_0.y) > 1.5f)
    {

        if(((&kernelContext_2)->u_0->radii_0.z) <= 0.0f)
        {

#line 238
            dx_2 = 0.0f;

#line 238
        }
        else
        {

#line 238
            dx_2 = (_S18 - (&kernelContext_2)->u_0->radii_0.x) / (&kernelContext_2)->u_0->radii_0.z;

#line 238
        }

#line 238
        float dy_2;
        if(((&kernelContext_2)->u_0->radii_0.w) <= 0.0f)
        {

#line 239
            dy_2 = 0.0f;

#line 239
        }
        else
        {

#line 239
            dy_2 = (_S19 - (&kernelContext_2)->u_0->radii_0.y) / (&kernelContext_2)->u_0->radii_0.w;

#line 239
        }

#line 239
        srgb_1 = gradientColor_0((&kernelContext_2)->u_0->colorA_0, (&kernelContext_2)->u_0->colorB_0, clamp(sqrt(dx_2 * dx_2 + dy_2 * dy_2), 0.0f, 1.0f), (&kernelContext_2)->u_0->flags_0.w);

#line 235
    }
    else
    {

#line 243
        if(((&kernelContext_2)->u_0->flags_0.y) > 0.5f)
        {
            float2 axis_1 = (&kernelContext_2)->u_0->radii_0.zw - (&kernelContext_2)->u_0->radii_0.xy;
            float len2_1 = dot(axis_1, axis_1);
            if(len2_1 <= 0.0f)
            {

#line 247
                dx_2 = 0.0f;

#line 247
            }
            else
            {

#line 247
                dx_2 = clamp(dot(local_1 - (&kernelContext_2)->u_0->radii_0.xy, axis_1) / len2_1, 0.0f, 1.0f);

#line 247
            }

#line 247
            srgb_1 = gradientColor_0((&kernelContext_2)->u_0->colorA_0, (&kernelContext_2)->u_0->colorB_0, dx_2, (&kernelContext_2)->u_0->flags_0.w);

#line 243
        }
        else
        {

#line 243
            srgb_1 = _S23;

#line 243
        }

#line 235
    }

#line 251
    float a_1 = srgb_1.w * coverage_3;

#line 251
    pixelOutput_1 _S24 = { float4(srgb_1.xyz * float3(a_1) , a_1) };
    return _S24;
}


#line 252
struct pixelOutput_2
{
    float4 output_3 [[color(0)]];
};


#line 262
[[fragment]] pixelOutput_2 blur_down(float4 position_2 [[position]], DrawUniforms_0 constant* u_4 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_4 [[texture(0)]], texture2d<float, access::sample> colorTexture_4 [[texture(1)]], sampler textureSampler_4 [[sampler(0)]])
{

#line 262
    thread KernelContext_0 kernelContext_3;

#line 262
    (&kernelContext_3)->u_0 = u_4;

#line 262
    (&kernelContext_3)->coverageTexture_0 = coverageTexture_4;

#line 262
    (&kernelContext_3)->colorTexture_0 = colorTexture_4;

#line 262
    (&kernelContext_3)->textureSampler_0 = textureSampler_4;

    float2 uv_1 = position_2.xy / (u_4->rect_0.zw * float2(2.0f) );
    float2 half_1 = u_4->gradient_0.xy;

#line 270
    float2 _S25 = float2(half_1.x, - half_1.y);

#line 270
    pixelOutput_2 _S26 = { (((colorTexture_4).sample((textureSampler_4), (uv_1))) * float4(4.0f)  + ((colorTexture_4).sample((textureSampler_4), (uv_1 - half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + _S25))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 - _S25)))) / float4(8.0f)  };

    return _S26;
}


#line 272
struct pixelOutput_3
{
    float4 output_4 [[color(0)]];
};


#line 276
[[fragment]] pixelOutput_3 blur_up(float4 position_3 [[position]], DrawUniforms_0 constant* u_5 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_5 [[texture(0)]], texture2d<float, access::sample> colorTexture_5 [[texture(1)]], sampler textureSampler_5 [[sampler(0)]])
{

#line 276
    thread KernelContext_0 kernelContext_4;

#line 276
    (&kernelContext_4)->u_0 = u_5;

#line 276
    (&kernelContext_4)->coverageTexture_0 = coverageTexture_5;

#line 276
    (&kernelContext_4)->colorTexture_0 = colorTexture_5;

#line 276
    (&kernelContext_4)->textureSampler_0 = textureSampler_5;

    float2 uv_2 = position_3.xy / (u_5->rect_0.zw * float2(2.0f) );
    float2 half_2 = u_5->gradient_0.xy;

    float _S27 = half_2.x;

#line 281
    float _S28 = - _S27;
    float _S29 = half_2.y;

#line 282
    float4 _S30 = float4(2.0f) ;



    float _S31 = - _S29;

#line 286
    pixelOutput_3 _S32 = { (((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S28 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S28, _S29)))) * _S30 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S29 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S27, _S29)))) * _S30 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S27 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S27, _S31)))) * _S30 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S31 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S28, _S31)))) * _S30) / float4(12.0f)  };


    return _S32;
}


#line 289
struct pixelOutput_4
{
    float4 output_5 [[color(0)]];
};


#line 299
[[fragment]] pixelOutput_4 layer_composite(float4 position_4 [[position]], DrawUniforms_0 constant* u_6 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_6 [[texture(0)]], texture2d<float, access::sample> colorTexture_6 [[texture(1)]], sampler textureSampler_6 [[sampler(0)]])
{

#line 299
    thread KernelContext_0 kernelContext_5;

#line 299
    (&kernelContext_5)->u_0 = u_6;

#line 299
    (&kernelContext_5)->coverageTexture_0 = coverageTexture_6;

#line 299
    (&kernelContext_5)->colorTexture_0 = colorTexture_6;

#line 299
    (&kernelContext_5)->textureSampler_0 = textureSampler_6;

    float2 pixel_2 = position_4.xy;

    float _S33 = pixel_2.x;

#line 303
    float _S34 = pixel_2.y;



    float2 uv_3 = (float2(_S33 * u_6->inv0_0.x + _S34 * u_6->inv0_0.y + u_6->inv0_0.z, _S33 * u_6->inv1_0.x + _S34 * u_6->inv1_0.y + u_6->inv1_0.z) - (u_6->rect_0.xy - u_6->rect_0.zw)) / (u_6->rect_0.zw * float2(2.0f) );
    float _S35 = uv_3.x;

#line 308
    bool _S36;

#line 308
    if(_S35 < 0.0f)
    {

#line 308
        _S36 = true;

#line 308
    }
    else
    {

#line 308
        _S36 = _S35 >= 1.0f;

#line 308
    }

#line 308
    if(_S36)
    {

#line 308
        _S36 = true;

#line 308
    }
    else
    {

#line 308
        _S36 = (uv_3.y) < 0.0f;

#line 308
    }

#line 308
    if(_S36)
    {

#line 308
        _S36 = true;

#line 308
    }
    else
    {

#line 308
        _S36 = (uv_3.y) >= 1.0f;

#line 308
    }

#line 308
    if(_S36)
    {

#line 308
        discard_fragment();

#line 308
    }



    int3 _S37 = int3(min(int((&kernelContext_5)->u_0->gradient_0.x) - int(1), int(_S35 * (&kernelContext_5)->u_0->gradient_0.x)), min(int((&kernelContext_5)->u_0->gradient_0.y) - int(1), int(uv_3.y * (&kernelContext_5)->u_0->gradient_0.y)), int(0));

#line 312
    float4 texel_0 = (((&kernelContext_5)->colorTexture_0).read(vec<uint,2>(((_S37)).xy), uint(((_S37)).z)));

    float alpha_0 = (&kernelContext_5)->u_0->colorA_0.w;

#line 314
    float alpha_1;
    if(((&kernelContext_5)->u_0->flags_0.z) > 0.5f)
    {

#line 315
        alpha_1 = alpha_0 * clamp(0.5f - sdRoundedRect_0(pixel_2 - (&kernelContext_5)->u_0->clipRect_0.xy, (&kernelContext_5)->u_0->clipRect_0.zw, (&kernelContext_5)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 315
    }
    else
    {

#line 315
        alpha_1 = alpha_0;

#line 315
    }

#line 320
    if(alpha_1 <= 0.0f)
    {

#line 320
        discard_fragment();

#line 320
    }

#line 320
    pixelOutput_4 _S38 = { texel_0 * float4(alpha_1)  };

    return _S38;
}


#line 41
float linearToSrgb_0(float c_0)
{
    float _S39 = clamp(c_0, 0.0f, 1.0f);

#line 43
    float _S40;
    if(_S39 <= 0.00313080009073019f)
    {

#line 44
        _S40 = _S39 * 12.92000007629394531f;

#line 44
    }
    else
    {

#line 44
        _S40 = 1.0549999475479126f * pow(_S39, 0.4166666567325592f) - 0.05499999970197678f;

#line 44
    }

#line 44
    return _S40;
}

float3 linearToSrgb3_0(float3 c_1)
{
    return float3(linearToSrgb_0(c_1.x), linearToSrgb_0(c_1.y), linearToSrgb_0(c_1.z));
}


#line 49
struct pixelOutput_5
{
    float4 output_6 [[color(0)]];
};


#line 330
[[fragment]] pixelOutput_5 textured_rgba_fragment(float4 position_5 [[position]], DrawUniforms_0 constant* u_7 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_7 [[texture(0)]], texture2d<float, access::sample> colorTexture_7 [[texture(1)]], sampler textureSampler_7 [[sampler(0)]])
{

#line 330
    thread KernelContext_0 kernelContext_6;

#line 330
    (&kernelContext_6)->u_0 = u_7;

#line 330
    (&kernelContext_6)->coverageTexture_0 = coverageTexture_7;

#line 330
    (&kernelContext_6)->colorTexture_0 = colorTexture_7;

#line 330
    (&kernelContext_6)->textureSampler_0 = textureSampler_7;

    float2 pixel_3 = position_5.xy;

    float _S41 = pixel_3.x;

#line 334
    float _S42 = pixel_3.y;



    float2 uv_4 = (float2(_S41 * u_7->inv0_0.x + _S42 * u_7->inv0_0.y + u_7->inv0_0.z, _S41 * u_7->inv1_0.x + _S42 * u_7->inv1_0.y + u_7->inv1_0.z) - (u_7->rect_0.xy - u_7->rect_0.zw)) / (u_7->rect_0.zw * float2(2.0f) );
    float _S43 = uv_4.x;

#line 339
    bool _S44;

#line 339
    if(_S43 < 0.0f)
    {

#line 339
        _S44 = true;

#line 339
    }
    else
    {

#line 339
        _S44 = _S43 >= 1.0f;

#line 339
    }

#line 339
    if(_S44)
    {

#line 339
        _S44 = true;

#line 339
    }
    else
    {

#line 339
        _S44 = (uv_4.y) < 0.0f;

#line 339
    }

#line 339
    if(_S44)
    {

#line 339
        _S44 = true;

#line 339
    }
    else
    {

#line 339
        _S44 = (uv_4.y) >= 1.0f;

#line 339
    }

#line 339
    if(_S44)
    {

#line 339
        discard_fragment();

#line 339
    }



    int3 _S45 = int3(min(int((&kernelContext_6)->u_0->gradient_0.x) - int(1), int(_S43 * (&kernelContext_6)->u_0->gradient_0.x)), min(int((&kernelContext_6)->u_0->gradient_0.y) - int(1), int(uv_4.y * (&kernelContext_6)->u_0->gradient_0.y)), int(0));

#line 343
    float4 texel_1 = (((&kernelContext_6)->colorTexture_0).read(vec<uint,2>(((_S45)).xy), uint(((_S45)).z)));

#line 343
    float coverage_5;


    if(((&kernelContext_6)->u_0->flags_0.z) > 0.5f)
    {

#line 346
        coverage_5 = clamp(0.5f - sdRoundedRect_0(pixel_3 - (&kernelContext_6)->u_0->clipRect_0.xy, (&kernelContext_6)->u_0->clipRect_0.zw, (&kernelContext_6)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 346
    }
    else
    {

#line 346
        coverage_5 = 1.0f;

#line 346
    }

#line 352
    float a_2 = texel_1.w * coverage_5;
    if(a_2 <= 0.0f)
    {

#line 353
        discard_fragment();

#line 353
    }

#line 353
    pixelOutput_5 _S46 = { float4(linearToSrgb3_0(texel_1.xyz) * float3(a_2) , a_2) };
    return _S46;
}


#line 361
float tileTexel_0(float offset_0, float period_0, float extent_0, float repeats_0, float size_0)
{

#line 361
    bool _S47;

    if(!(period_0 > 0.0f))
    {

#line 363
        _S47 = true;

#line 363
    }
    else
    {

#line 363
        _S47 = !(extent_0 > 0.0f);

#line 363
    }

#line 363
    if(_S47)
    {

#line 363
        _S47 = true;

#line 363
    }
    else
    {

#line 363
        _S47 = size_0 <= 0.0f;

#line 363
    }

#line 363
    if(_S47)
    {

#line 363
        return -1.0f;
    }

#line 364
    float cell_0 = floor(offset_0 / period_0);
    float within_0 = offset_0 - cell_0 * period_0;

#line 365
    float cell_1;

#line 365
    float within_1;


    if(within_0 < 0.0f)
    {

#line 368
        float within_2 = within_0 + period_0;

#line 368
        cell_1 = cell_0 - 1.0f;

#line 368
        within_1 = within_2;

#line 368
    }
    else
    {

#line 369
        if(within_0 >= period_0)
        {

#line 369
            float within_3 = within_0 - period_0;

#line 369
            cell_1 = cell_0 + 1.0f;

#line 369
            within_1 = within_3;

#line 369
        }
        else
        {

#line 369
            cell_1 = cell_0;

#line 369
            within_1 = within_0;

#line 369
        }

#line 368
    }

    if(repeats_0 < 0.5f)
    {

#line 370
        _S47 = cell_1 != 0.0f;

#line 370
    }
    else
    {

#line 370
        _S47 = false;

#line 370
    }

#line 370
    if(_S47)
    {

#line 370
        return -1.0f;
    }

#line 371
    if(within_1 >= extent_0)
    {

#line 371
        _S47 = extent_0 < period_0;

#line 371
    }
    else
    {

#line 371
        _S47 = false;

#line 371
    }

#line 371
    if(_S47)
    {

#line 371
        return -1.0f;
    }

#line 372
    return min(within_1 / extent_0, 1.0f) * size_0;
}


int tileIndex_0(int index_0, int size_1, float wraps_0)
{

#line 376
    int _S48;

    if(wraps_0 > 0.5f)
    {

#line 378
        int _S49 = index_0 % size_1;

#line 378
        int _S50 = (_S49 + size_1) % size_1;

#line 378
        _S48 = _S50;

#line 378
    }
    else
    {

#line 378
        _S48 = clamp(index_0, int(0), size_1 - int(1));

#line 378
    }

#line 378
    return _S48;
}


float4 tileTexelPremultiplied_0(int x_0, int y_0, KernelContext_0 thread* kernelContext_7)
{
    int3 _S51 = int3(x_0, y_0, int(0));

#line 384
    float4 texel_2 = ((kernelContext_7->colorTexture_0).read(vec<uint,2>(((_S51)).xy), uint(((_S51)).z)));
    float _S52 = texel_2.w;

#line 385
    return float4(texel_2.xyz * float3(_S52) , _S52);
}


#line 385
struct pixelOutput_6
{
    float4 output_7 [[color(0)]];
};


#line 397
[[fragment]] pixelOutput_6 tiled_rgba_fragment(float4 position_6 [[position]], DrawUniforms_0 constant* u_8 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_8 [[texture(0)]], texture2d<float, access::sample> colorTexture_8 [[texture(1)]], sampler textureSampler_8 [[sampler(0)]])
{

#line 397
    thread KernelContext_0 kernelContext_8;

#line 397
    (&kernelContext_8)->u_0 = u_8;

#line 397
    (&kernelContext_8)->coverageTexture_0 = coverageTexture_8;

#line 397
    (&kernelContext_8)->colorTexture_0 = colorTexture_8;

#line 397
    (&kernelContext_8)->textureSampler_0 = textureSampler_8;

    float2 pixel_4 = position_6.xy;

    float _S53 = pixel_4.x;

#line 401
    float _S54 = pixel_4.y;

#line 401
    float _S55 = _S53 * u_8->inv0_0.x + _S54 * u_8->inv0_0.y + u_8->inv0_0.z;
    float _S56 = _S53 * u_8->inv1_0.x + _S54 * u_8->inv1_0.y + u_8->inv1_0.z;



    float2 inside_0 = (float2(_S55, _S56) - (u_8->rect_0.xy - u_8->rect_0.zw)) / (u_8->rect_0.zw * float2(2.0f) );
    float _S57 = inside_0.x;

#line 407
    bool _S58;

#line 407
    if(_S57 < 0.0f)
    {

#line 407
        _S58 = true;

#line 407
    }
    else
    {

#line 407
        _S58 = _S57 >= 1.0f;

#line 407
    }

#line 407
    if(_S58)
    {

#line 407
        _S58 = true;

#line 407
    }
    else
    {

#line 407
        _S58 = (inside_0.y) < 0.0f;

#line 407
    }

#line 407
    if(_S58)
    {

#line 407
        _S58 = true;

#line 407
    }
    else
    {

#line 407
        _S58 = (inside_0.y) >= 1.0f;

#line 407
    }

#line 407
    if(_S58)
    {

#line 407
        discard_fragment();

#line 407
    }

    float x_1 = tileTexel_0(_S55 - (&kernelContext_8)->u_0->radii_0.x, (&kernelContext_8)->u_0->radii_0.z, (&kernelContext_8)->u_0->colorA_0.x, (&kernelContext_8)->u_0->colorB_0.x, (&kernelContext_8)->u_0->gradient_0.x);
    if(x_1 < 0.0f)
    {

#line 410
        discard_fragment();

#line 410
    }
    float y_1 = tileTexel_0(_S56 - (&kernelContext_8)->u_0->radii_0.y, (&kernelContext_8)->u_0->radii_0.w, (&kernelContext_8)->u_0->colorA_0.y, (&kernelContext_8)->u_0->colorB_0.y, (&kernelContext_8)->u_0->gradient_0.y);
    if(y_1 < 0.0f)
    {

#line 412
        discard_fragment();

#line 412
    }

    int width_0 = int((&kernelContext_8)->u_0->gradient_0.x);
    int height_0 = int((&kernelContext_8)->u_0->gradient_0.y);
    float fx_0 = x_1 - 0.5f;
    float fy_0 = y_1 - 0.5f;
    float x0_0 = floor(fx_0);
    float y0_0 = floor(fy_0);
    float ax_0 = fx_0 - x0_0;
    float ay_0 = fy_0 - y0_0;
    int _S59 = int(x0_0);

#line 422
    int left_0 = tileIndex_0(_S59, width_0, (&kernelContext_8)->u_0->colorB_0.z);
    int right_0 = tileIndex_0(_S59 + int(1), width_0, (&kernelContext_8)->u_0->colorB_0.z);
    int _S60 = int(y0_0);

#line 424
    int top_0 = tileIndex_0(_S60, height_0, (&kernelContext_8)->u_0->colorB_0.w);
    int bottom_0 = tileIndex_0(_S60 + int(1), height_0, (&kernelContext_8)->u_0->colorB_0.w);

#line 425
    float4 _S61 = tileTexelPremultiplied_0(left_0, top_0, &kernelContext_8);

#line 425
    float4 _S62 = tileTexelPremultiplied_0(right_0, top_0, &kernelContext_8);
    float4 _S63 = float4(ax_0) ;

#line 426
    float4 above_0 = mix(_S61, _S62, _S63);

#line 426
    float4 _S64 = tileTexelPremultiplied_0(left_0, bottom_0, &kernelContext_8);

#line 426
    float4 _S65 = tileTexelPremultiplied_0(right_0, bottom_0, &kernelContext_8);

    float4 filtered_0 = mix(above_0, mix(_S64, _S65, _S63), float4(ay_0) );

    float coverage_6 = (&kernelContext_8)->u_0->colorA_0.w;

#line 430
    float coverage_7;
    if(((&kernelContext_8)->u_0->flags_0.z) > 0.5f)
    {

#line 431
        coverage_7 = coverage_6 * clamp(0.5f - sdRoundedRect_0(pixel_4 - (&kernelContext_8)->u_0->clipRect_0.xy, (&kernelContext_8)->u_0->clipRect_0.zw, (&kernelContext_8)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 431
    }
    else
    {

#line 431
        coverage_7 = coverage_6;

#line 431
    }

#line 437
    float _S66 = filtered_0.w;

#line 437
    if(_S66 <= 0.0f)
    {

#line 437
        discard_fragment();

#line 437
    }

#line 437
    float3 _S67 = float3(_S66) ;


    float4 result_0 = float4(linearToSrgb3_0(filtered_0.xyz / _S67) * _S67, _S66) * float4(coverage_7) ;
    if((result_0.w) <= 0.0f)
    {

#line 441
        discard_fragment();

#line 441
    }

#line 441
    pixelOutput_6 _S68 = { result_0 };
    return _S68;
}


#line 454
float maskParameter_0(float2 local_2, KernelContext_0 thread* kernelContext_9)
{

#line 454
    float dx_3;

    if((kernelContext_9->u_0->flags_0.y) > 1.5f)
    {
        float2 offset_1 = local_2 - kernelContext_9->u_0->gradient_0.xy;

#line 458
        bool beyond_0;



        if((kernelContext_9->u_0->gradient_0.z) > 0.0f)
        {

#line 462
            float _S69 = clamp(offset_1.x / kernelContext_9->u_0->gradient_0.z, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 462
            beyond_0 = false;

#line 462
            dx_3 = _S69;

#line 462
        }
        else
        {

#line 462
            beyond_0 = (offset_1.x) != 0.0f;

#line 462
            dx_3 = 0.0f;

#line 462
        }

#line 462
        float dy_3;
        if((kernelContext_9->u_0->gradient_0.w) > 0.0f)
        {

#line 463
            dy_3 = clamp(offset_1.y / kernelContext_9->u_0->gradient_0.w, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 463
        }
        else
        {

#line 463
            if((offset_1.y) != 0.0f)
            {

#line 463
                beyond_0 = true;

#line 463
            }

#line 463
            dy_3 = 0.0f;

#line 463
        }
        if(beyond_0)
        {

#line 464
            dx_3 = 9.9999998430674944e+17f;

#line 464
        }
        else
        {

#line 464
            dx_3 = min(sqrt(dx_3 * dx_3 + dy_3 * dy_3), 9.9999998430674944e+17f);

#line 464
        }

#line 464
        return dx_3;
    }
    float2 axis_2 = kernelContext_9->u_0->gradient_0.zw - kernelContext_9->u_0->gradient_0.xy;
    float len2_2 = dot(axis_2, axis_2);
    if(len2_2 <= 0.0f)
    {

#line 468
        dx_3 = 0.0f;

#line 468
    }
    else
    {

#line 468
        dx_3 = clamp(dot(local_2 - kernelContext_9->u_0->gradient_0.xy, axis_2) / len2_2, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 468
    }

#line 468
    return dx_3;
}


#line 479
float maskStopOpacity_0(int index_1, KernelContext_0 thread* kernelContext_10)
{
    int width_1 = int(kernelContext_10->u_0->colorB_0.x);
    int _S70 = index_1 % width_1;

#line 482
    int _S71 = int(kernelContext_10->u_0->colorB_0.y);

#line 482
    int _S72 = index_1 / width_1;

#line 482
    int3 _S73 = int3(_S70, _S71 + _S72, int(0));

#line 482
    return ((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S73)).xy), uint(((_S73)).z)).x);
}


#line 473
float maskStopOffset_0(int index_2, KernelContext_0 thread* kernelContext_11)
{
    int width_2 = int(kernelContext_11->u_0->colorB_0.x);
    int _S74 = index_2 % width_2;

#line 476
    int _S75 = index_2 / width_2;

#line 476
    int3 _S76 = int3(_S74, _S75, int(0));

#line 476
    return ((kernelContext_11->coverageTexture_0).read(vec<uint,2>(((_S76)).xy), uint(((_S76)).z)).x);
}


#line 490
float maskOpacity_0(float t_2, KernelContext_0 thread* kernelContext_12)
{
    int count_0 = int(kernelContext_12->u_0->flags_0.w);
    if(t_2 != t_2)
    {

#line 493
        float _S77 = maskStopOpacity_0(count_0 - int(1), kernelContext_12);

#line 493
        return _S77;
    }

#line 493
    int low_0 = int(0);

#line 493
    int high_0 = count_0;


    for(;;)
    {

#line 496
        if(low_0 < high_0)
        {
        }
        else
        {

#line 496
            break;
        }
        int middle_0 = (low_0 + high_0) / int(2);

#line 498
        float _S78 = maskStopOffset_0(middle_0, kernelContext_12);
        if(_S78 <= t_2)
        {

#line 499
            low_0 = middle_0 + int(1);

#line 499
        }
        else
        {

#line 499
            high_0 = middle_0;

#line 499
        }

#line 496
    }

#line 501
    int at_0 = low_0 - int(1);
    if(at_0 < int(0))
    {

#line 502
        float _S79 = maskStopOpacity_0(int(0), kernelContext_12);

#line 502
        return _S79;
    }

#line 503
    int _S80 = count_0 - int(1);

#line 503
    if(at_0 == _S80)
    {

#line 503
        float _S81 = maskStopOpacity_0(_S80, kernelContext_12);

#line 503
        return _S81;
    }

#line 503
    float _S82 = maskStopOffset_0(at_0, kernelContext_12);

    int _S83 = at_0 + int(1);

#line 505
    float _S84 = maskStopOffset_0(_S83, kernelContext_12);

#line 505
    float _S85 = maskStopOpacity_0(at_0, kernelContext_12);

#line 505
    float _S86 = maskStopOpacity_0(_S83, kernelContext_12);


    return _S85 + (_S86 - _S85) * saturate((t_2 - _S82) / (_S84 - _S82));
}


#line 508
struct pixelOutput_7
{
    float4 output_8 [[color(0)]];
};


#line 519
[[fragment]] pixelOutput_7 opacity_mask_composite(float4 position_7 [[position]], DrawUniforms_0 constant* u_9 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_9 [[texture(0)]], texture2d<float, access::sample> colorTexture_9 [[texture(1)]], sampler textureSampler_9 [[sampler(0)]])
{

#line 519
    thread KernelContext_0 kernelContext_13;

#line 519
    (&kernelContext_13)->u_0 = u_9;

#line 519
    (&kernelContext_13)->coverageTexture_0 = coverageTexture_9;

#line 519
    (&kernelContext_13)->colorTexture_0 = colorTexture_9;

#line 519
    (&kernelContext_13)->textureSampler_0 = textureSampler_9;

    float2 pixel_5 = position_7.xy;

    float _S87 = pixel_5.x;

#line 523
    float _S88 = pixel_5.y;

#line 522
    float2 local_3 = float2(_S87 * u_9->inv0_0.x + _S88 * u_9->inv0_0.y + u_9->inv0_0.z, _S87 * u_9->inv1_0.x + _S88 * u_9->inv1_0.y + u_9->inv1_0.z);

#line 528
    float edge_0 = clamp(0.5f - sdRoundedRect_0(local_3 - u_9->rect_0.xy, u_9->rect_0.zw, float4(0.0f, 0.0f, 0.0f, 0.0f)) * u_9->inv0_0.w, 0.0f, 1.0f);
    if(edge_0 <= 0.0f)
    {

#line 529
        discard_fragment();

#line 529
    }

    int3 _S89 = int3(int2(pixel_5), int(0));

#line 531
    float4 texel_3 = (((&kernelContext_13)->colorTexture_0).read(vec<uint,2>(((_S89)).xy), uint(((_S89)).z)));
    if((texel_3.w) <= 0.0f)
    {

#line 532
        discard_fragment();

#line 532
    }

    float _S90 = (&kernelContext_13)->u_0->colorA_0.w * edge_0;

#line 534
    float _S91 = maskParameter_0(local_3, &kernelContext_13);

#line 534
    float _S92 = maskOpacity_0(_S91, &kernelContext_13);

#line 534
    float alpha_2 = _S90 * _S92;

#line 534
    float alpha_3;
    if(((&kernelContext_13)->u_0->flags_0.z) > 0.5f)
    {

#line 535
        alpha_3 = alpha_2 * clamp(0.5f - sdRoundedRect_0(pixel_5 - (&kernelContext_13)->u_0->clipRect_0.xy, (&kernelContext_13)->u_0->clipRect_0.zw, (&kernelContext_13)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 535
    }
    else
    {

#line 535
        alpha_3 = alpha_2;

#line 535
    }

#line 542
    if(!(alpha_3 > 0.0f))
    {

#line 542
        discard_fragment();

#line 542
    }

#line 542
    pixelOutput_7 _S93 = { texel_3 * float4(min(alpha_3, 1.0f))  };

    return _S93;
}

